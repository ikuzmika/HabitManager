using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HabitManager.DataModels;
using Microsoft.Maui.Storage;

namespace HabitManager.App.Services;

public sealed class SyncApiException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

public partial class HabitApiClient
{
    private const string SessionKey = "habitmanager.offline.session.v1";
    private sealed record SavedSession(
        string UserId,
        string Nickname,
        string Token,
        string Server,
        string? Email = null);

    // Call only after LoginAsync has validated /api/profile/me and set Authorization.
    public async Task RememberOfflineSessionAsync(string nickname)
    {
        var token =
            _httpClient.DefaultRequestHeaders.Authorization?.Parameter;

        if (string.IsNullOrWhiteSpace(CurrentUserId) ||
            string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "Sign in before saving a session.");
        }

        await SecureStorage.Default.SetAsync(
            SessionKey,
            JsonSerializer.Serialize(
                new SavedSession(
                    CurrentUserId,
                    nickname,
                    token,
                    _httpClient.BaseAddress!.AbsoluteUri,
                    CurrentEmail)));
    }

    // Returns null when this installation has no previous signed-in account.
    public async Task<string?> ResumeOfflineSessionAsync()
    {
        var text = await SecureStorage.Default.GetAsync(SessionKey);

        if (text is null)
        {
            return null;
        }

        var session = JsonSerializer.Deserialize<SavedSession>(text);

        if (session is null ||
            session.Server != _httpClient.BaseAddress?.AbsoluteUri ||
            string.IsNullOrWhiteSpace(session.UserId) ||
            string.IsNullOrWhiteSpace(session.Token))
        {
            return null;
        }

        CurrentUserId = session.UserId;
        CurrentNickname = session.Nickname;
        CurrentEmail = session.Email;

        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", session.Token);

        return session.Nickname;
    }

    public void ForgetOfflineSession()
    {
        SecureStorage.Default.Remove(SessionKey);

        CurrentUserId = null;
        CurrentNickname = null;
        CurrentEmail = null;

        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    private HttpRequestMessage MobileRequest(HttpMethod method, string userId)
    {
        var bearer = _httpClient.DefaultRequestHeaders.Authorization;
        if (CurrentUserId != userId || bearer?.Scheme != "Bearer" || string.IsNullOrEmpty(bearer.Parameter))
            throw new SyncApiException(HttpStatusCode.Unauthorized, "Sign in again to synchronize.");
        var r = new HttpRequestMessage(method, "api/mobile-sync");
        r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer.Parameter);
        r.Headers.Add("X-Habit-Account", userId);
        return r;
    }

    private static async Task CheckMobileResponse(HttpResponseMessage r, CancellationToken ct)
    {
        if (r.IsSuccessStatusCode) return;
        string message = $"Synchronization failed (HTTP {(int)r.StatusCode}).";
        try
        {
            using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync(ct));
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
                foreach (var key in new[] { "detail", "title" })
                    if (doc.RootElement.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrWhiteSpace(p.GetString())) { message = p.GetString()!; break; }
        }
        catch (JsonException) { }
        throw new SyncApiException(r.StatusCode, message);
    }

    public async Task SendMobileChangeAsync(string userId, MobileChangeRequest change, CancellationToken ct)
    {
        using var req = MobileRequest(HttpMethod.Post, userId);
        req.Content = JsonContent.Create(change);
        using var r = await _httpClient.SendAsync(req, ct);
        await CheckMobileResponse(r, ct);
    }

    public async Task<List<HabitDto>> GetMobileSnapshotAsync(string userId, CancellationToken ct)
    {
        using var req = MobileRequest(HttpMethod.Get, userId);
        using var r = await _httpClient.SendAsync(req, ct);
        await CheckMobileResponse(r, ct);
        return await r.Content.ReadFromJsonAsync<List<HabitDto>>(ct)
            ?? throw new InvalidDataException("The server returned an empty response.");
    }
}
