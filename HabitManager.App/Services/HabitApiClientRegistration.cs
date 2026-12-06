using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HabitManager.DataModels;

namespace HabitManager.App.Services;

public partial class HabitApiClient
{
    public async Task RegisterAsync(
        string nickname,
        string email,
        string password)
    {
        if (_httpClient.BaseAddress?.Scheme
            != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Registration requires a secure HTTPS connection.");
        }

        var request = new RegisterAccountRequest
        {
            Nickname = nickname.Trim(),
            Email = email.Trim(),
            Password = password
        };

        using var response =
            await _httpClient.PostAsJsonAsync(
                "api/auth/register-with-nickname",
                request);

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode ==
            HttpStatusCode.ServiceUnavailable)
        {
            throw new HttpRequestException(
                "Server unavailable.",
                null,
                response.StatusCode);
        }

        if (response.StatusCode ==
            HttpStatusCode.Conflict)
        {
            throw new InvalidOperationException(
                "An account with this email address already exists.");
        }

        string content =
            await response.Content.ReadAsStringAsync();

        var errors = new List<string>();

        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                using var document =
                    JsonDocument.Parse(content);

                var root = document.RootElement;

                if (root.ValueKind == JsonValueKind.Object &&
                    root.TryGetProperty(
                        "errors",
                        out var validationErrors) &&
                    validationErrors.ValueKind ==
                    JsonValueKind.Object)
                {
                    foreach (var property in
                             validationErrors.EnumerateObject())
                    {
                        if (property.Value.ValueKind !=
                            JsonValueKind.Array)
                        {
                            continue;
                        }

                        foreach (var error in
                                 property.Value.EnumerateArray())
                        {
                            if (error.ValueKind !=
                                JsonValueKind.String)
                            {
                                continue;
                            }

                            string? message = error.GetString();

                            if (!string.IsNullOrWhiteSpace(message))
                            {
                                errors.Add(message);
                            }
                        }
                    }
                }
            }
            catch (JsonException)
            {
                // Use the existing HTTP error handler.
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                string.Join(
                    Environment.NewLine,
                    errors.Distinct()));
        }

        await EnsureSuccessAsync(response);
    }
}