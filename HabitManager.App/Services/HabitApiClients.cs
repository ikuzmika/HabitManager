using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HabitManager.DataModels;

namespace HabitManager.App.Services;

public partial class HabitApiClient
{
    private readonly HttpClient _httpClient;
    
    public string? CurrentNickname { get; private set; }
    
    public string? CurrentEmail { get; private set; }
    
    public string? CurrentUserId { get; private set; }
    
    public void RestoreDisplayName(string nickname)
    {
        CurrentNickname = nickname;
    }

    public HabitApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }
    
    private sealed record LoginResponse(string AccessToken);

    public async Task LoginAsync(string email, string password)
    {
        if (_httpClient.BaseAddress?.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Sign-in requires a secure HTTPS connection to the API.");
        }

        // Start a new session without reusing the previous account's token.
        _httpClient.DefaultRequestHeaders.Authorization = null;
        CurrentNickname = null;
        CurrentUserId = null;
        CurrentEmail = null;

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                "api/auth/login?useCookies=false",
                new { email = email.Trim(), password });

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                throw new InvalidOperationException(
                    "Sign-in failed. Check your email and password.");
            }

            await EnsureSuccessAsync(response);

            var login = await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (string.IsNullOrWhiteSpace(login?.AccessToken))
            {
                throw new InvalidOperationException(
                    "The server did not return an access token.");
            }

            var authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

            using var profileRequest = new HttpRequestMessage(HttpMethod.Get, "api/profile/me");
            profileRequest.Headers.Authorization = authorization;

            using var profileResponse = await _httpClient.SendAsync(profileRequest);
            await EnsureSuccessAsync(profileResponse);

            var profile = await profileResponse.Content.ReadFromJsonAsync<UserProfileDto>()
                          ?? throw new InvalidOperationException("The server returned an empty profile.");
            
            if (string.IsNullOrWhiteSpace(profile?.UserId))
            {
                throw new InvalidOperationException(
                    "The server did not return a user ID.");
            }

            CurrentUserId = profile.UserId;
            CurrentNickname = profile.Nickname?.Trim();
            CurrentEmail = profile.Email ?? email.Trim();
            _httpClient.DefaultRequestHeaders.Authorization = authorization;
            await RememberOfflineSessionAsync(profile.Nickname ?? string.Empty);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                "Cannot connect securely to the API. Check the server address and connection.",
                ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new InvalidOperationException(
                "The server did not respond in time. Please try again.", ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "The server returned an invalid sign-in response.", ex);
        }
    }

    public void Logout()
    {
        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<List<HabitDto>> GetAllAsync()
    {
        try
        {
            using var response = await _httpClient.GetAsync("api/habits");

            await EnsureSuccessAsync(response);

            return await response.Content.ReadFromJsonAsync<List<HabitDto>>()
                ?? throw new InvalidOperationException(
                    "The server returned an empty response.");
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException(
                "Cannot connect to the server. Check your connection and make sure the API is running.",
                exception);
        }
        catch (TaskCanceledException exception)
        {
            throw new InvalidOperationException(
                "The server did not respond in time. Please try again.",
                exception);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "The server returned an invalid response.",
                exception);
        }
    }

    public async Task<HabitDto> CreateAsync(CreateHabitRequest request)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                "api/habits",
                request);

            await EnsureSuccessAsync(response);

            return await response.Content.ReadFromJsonAsync<HabitDto>()
                   ?? throw new InvalidOperationException(
                       "The server returned an empty response.");
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException(
                "Cannot connect to the server. Check your connection and make sure the API is running.",
                exception);
        }
        catch (TaskCanceledException exception)
        {
            throw new InvalidOperationException(
                "The server did not respond in time. Check the habit list before trying again.",
                exception);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "The server returned an invalid response. Check the habit list before trying again.",
                exception);
        }
    }
    
    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }
        
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new InvalidOperationException(
                "Please sign in to access your habits.");
        }

        string message =
            $"The request failed (HTTP {(int)response.StatusCode}).";

        string content = await response.Content.ReadAsStringAsync();

        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                using var document = JsonDocument.Parse(content);
                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("detail", out var detail) &&
                        detail.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrWhiteSpace(detail.GetString()))
                    {
                        message = detail.GetString()!;
                    }
                    else if (root.TryGetProperty("title", out var title) &&
                             title.ValueKind == JsonValueKind.String &&
                             !string.IsNullOrWhiteSpace(title.GetString()))
                    {
                        message = title.GetString()!;
                    }
                }
            }
            catch (JsonException)
            {
                // Ja atbilde nav JSON, izmantojam HTTP kļūdas paziņojumu.
            }
        }

        throw new InvalidOperationException(message);
    }
    
    public async Task<HabitDto> UpdateAsync(UpdateHabitRequest request)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync(
                $"api/habits/{request.Id}",
                request);

            await EnsureSuccessAsync(response);

            return await response.Content.ReadFromJsonAsync<HabitDto>()
                   ?? throw new InvalidOperationException(
                       "The server returned an empty response.");
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException(
                "Cannot connect to the server. Check your connection and make sure the API is running.",
                exception);
        }
        catch (TaskCanceledException exception)
        {
            throw new InvalidOperationException(
                "The server did not respond in time. Reload the habit to check whether the changes were saved.",
                exception);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "The server returned an invalid response. Reload the habit to check whether the changes were saved.",
                exception);
        }
    }
    
    public Task CompleteAsync(Guid id, DateOnly date)
    {
        var request = new HabitCompletionRequest
        {
            HabitId = id,
            Date = date
        };

        return SendChangeAsync(() =>
            _httpClient.PostAsJsonAsync(
                $"api/habits/{id}/completions",
                request));
    }

    public Task UndoCompletionAsync(Guid id, DateOnly date)
    {
        string formattedDate = date.ToString(
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);

        return SendChangeAsync(() =>
            _httpClient.DeleteAsync(
                $"api/habits/{id}/completions/{formattedDate}"));
    }

    public Task SetArchivedAsync(Guid id, bool isArchived)
    {
        string url = $"api/habits/{id}/archive";

        return SendChangeAsync(() => isArchived
            ? _httpClient.PutAsync(url, null)
            : _httpClient.DeleteAsync(url));
    }

    private async Task SendChangeAsync(
        Func<Task<HttpResponseMessage>> sendRequest)
    {
        try
        {
            using var response = await sendRequest();

            await EnsureSuccessAsync(response);
        }
        catch (HttpRequestException exception)
        {
            throw new InvalidOperationException(
                "Cannot connect to the server. Check your connection and make sure the API is running.",
                exception);
        }
        catch (TaskCanceledException exception)
        {
            throw new InvalidOperationException(
                "The server did not respond in time. Reload the habit to check whether the changes were saved.",
                exception);
        }
    }
}