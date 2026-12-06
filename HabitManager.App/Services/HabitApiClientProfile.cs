using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HabitManager.DataModels;

namespace HabitManager.App.Services;

public partial class HabitApiClient
{
    public async Task GetProfileAsync()
    {
        using var response =
            await _httpClient.GetAsync("api/profile/me");

        await EnsureProfileSuccessAsync(response);
        await ReadAndCacheProfileAsync(response);
    }

    public async Task UpdateNicknameAsync(string nickname)
    {
        nickname = nickname.Trim();

        if (string.IsNullOrWhiteSpace(nickname))
        {
            throw new InvalidOperationException(
                "Enter a nickname.");
        }

        if (nickname.Length > 30)
        {
            throw new InvalidOperationException(
                "Nickname must be 30 characters or fewer.");
        }

        var request = new UpdateProfileRequest
        {
            Nickname = nickname
        };

        using var response = await _httpClient.PutAsJsonAsync(
            "api/profile/me",
            request);

        await EnsureProfileSuccessAsync(response);
        await ReadAndCacheProfileAsync(response);
    }

    public async Task ChangePasswordAsync(
        string currentPassword,
        string newPassword)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "api/auth/manage/info",
            new
            {
                oldPassword = currentPassword,
                newPassword
            });

        await EnsureProfileSuccessAsync(response);
    }

    private async Task ReadAndCacheProfileAsync(
        HttpResponseMessage response)
    {
        var profile =
            await response.Content.ReadFromJsonAsync<UserProfileDto>()
            ?? throw new InvalidOperationException(
                "The server returned an empty profile.");

        if (string.IsNullOrWhiteSpace(CurrentUserId) ||
            profile.UserId != CurrentUserId)
        {
            throw new InvalidOperationException(
                "The profile does not match the current account.");
        }

        CurrentNickname = profile.Nickname?.Trim();
        CurrentEmail = profile.Email ?? CurrentEmail;

        await RememberOfflineSessionAsync(
            CurrentNickname ?? string.Empty);
    }

    private static async Task EnsureProfileSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new InvalidOperationException(
                "Please sign in again.");
        }

        string message =
            $"The request failed (HTTP {(int)response.StatusCode}).";

        string content =
            await response.Content.ReadAsStringAsync();

        try
        {
            using var document = JsonDocument.Parse(content);

            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("errors", out var errors) &&
                    errors.ValueKind == JsonValueKind.Object)
                {
                    var messages = new List<string>();

                    foreach (var error in errors.EnumerateObject())
                    {
                        if (error.Value.ValueKind != JsonValueKind.Array)
                        {
                            continue;
                        }

                        foreach (var value in error.Value.EnumerateArray())
                        {
                            if (value.ValueKind == JsonValueKind.String)
                            {
                                messages.Add(value.GetString()!);
                            }
                        }
                    }

                    if (messages.Count > 0)
                    {
                        message = string.Join("\n", messages);

                        throw new InvalidOperationException(message);
                    }
                }

                if (root.TryGetProperty("detail", out var detail) &&
                    detail.ValueKind == JsonValueKind.String)
                {
                    message = detail.GetString()!;
                }
                else if (root.TryGetProperty("title", out var title) &&
                         title.ValueKind == JsonValueKind.String)
                {
                    message = title.GetString()!;
                }
            }
        }
        catch (JsonException)
        {
            // Use the default HTTP error message.
        }

        throw new InvalidOperationException(message);
    }
}