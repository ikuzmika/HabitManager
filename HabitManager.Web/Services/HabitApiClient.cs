using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HabitManager.DataModels;
using Microsoft.AspNetCore.Mvc;

namespace HabitManager.Web.Services;

public class HabitApiClient(HttpClient http)
{
    public async Task<List<HabitDto>> GetHabitsAsync(
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/habits");
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<HabitDto>>(
            cancellationToken: cancellationToken) ?? [];
    }
    
    public async Task<HabitDto?> GetHabitAsync(
        Guid id,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/habits/{id}");
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<HabitDto>(
            cancellationToken: cancellationToken);
    }
    
    public async Task<HabitDto> CreateHabitAsync(
        CreateHabitRequest habit,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/habits")
        {
            Content = JsonContent.Create(habit)
        };

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<HabitDto>(
                   cancellationToken: cancellationToken)
               ?? throw new InvalidOperationException(
                   "The API did not return the created habit.");
    }
    
    public async Task UpdateHabitAsync(
        Guid id,
        UpdateHabitRequest habit,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"api/habits/{id}")
        {
            Content = JsonContent.Create(habit)
        };

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
    
    public async Task ArchiveHabitAsync(
        Guid id,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Put, $"api/habits/{id}/archive");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
    
    public async Task UnarchiveHabitAsync(
        Guid id,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete, $"api/habits/{id}/archive");
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
    
    public async Task CompleteHabitAsync(
        Guid id,
        DateOnly date,
        string accessToken,
        CancellationToken cancellationToken)
    {
        var completion = new HabitCompletionRequest
        {
            HabitId = id,
            Date = date
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"api/habits/{id}/completions")
        {
            Content = JsonContent.Create(completion)
        };

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
    
    public async Task UndoCompletionAsync(
        Guid id,
        DateOnly date,
        string accessToken,
        CancellationToken cancellationToken)
    {
        string formattedDate = date.ToString(
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);
        using var request = new HttpRequestMessage(
            HttpMethod.Delete, $"api/habits/{id}/completions/{formattedDate}");
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
    
    public sealed record LoginResult(string AccessToken, int ExpiresIn);

    public async Task<LoginResult?> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(
            "api/auth/login?useCookies=false",
            new { email, password },
            cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<LoginResult>(
            cancellationToken: cancellationToken);
    }
    
    public async Task<ValidationProblemDetails?> ChangePasswordAsync(
        string currentPassword,
        string newPassword,
        string accessToken,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "api/auth/manage/info")
        {
            Content = JsonContent.Create(new
            {
                oldPassword = currentPassword,
                newPassword
            })
        };

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await http.SendAsync(
            request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            return await response.Content
                       .ReadFromJsonAsync<ValidationProblemDetails>(
                           cancellationToken: cancellationToken)
                   ?? new ValidationProblemDetails();
        }

        response.EnsureSuccessStatusCode();

        return null;
    }
}