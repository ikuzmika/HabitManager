using System.ComponentModel.DataAnnotations;
using System.Net;
using HabitManager.Infrastructure.Identity;
using HabitManager.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HabitManager.Web.Areas.Identity.Pages.Account;

[Authorize]
public class ChangePasswordModel(
    HabitApiClient api,
    SignInManager<ApplicationUser> signIn) : PageModel
{
    [BindProperty]
    [Required(ErrorMessage = "Enter your current password.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Enter a new password.")]
    [StringLength(100, MinimumLength = 6,
        ErrorMessage = "Password must be between 6 and 100 characters long.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Confirm your new password.")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword),
        ErrorMessage = "The passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var accessToken = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme,
            "access_token");

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            await signIn.SignOutAsync();

            return RedirectToPage("./Login");
        }

        try
        {
            var problem = await api.ChangePasswordAsync(
                CurrentPassword,
                NewPassword,
                accessToken,
                cancellationToken);

            if (problem is not null)
            {
                foreach (var error in problem.Errors)
                {
                    var field = error.Key switch
                    {
                        "PasswordMismatch" => nameof(CurrentPassword),

                        "OldPasswordRequired" => nameof(CurrentPassword),

                        _ when error.Key.StartsWith("Password")
                            => nameof(NewPassword),

                        _ => string.Empty
                    };

                    foreach (var message in error.Value)
                    {
                        ModelState.AddModelError(field, message);
                    }
                }

                if (problem.Errors.Count == 0)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Unable to change the password.");
                }

                return Page();
            }
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode is HttpStatusCode.Unauthorized
                or HttpStatusCode.Forbidden)
        {
            await signIn.SignOutAsync();

            return RedirectToPage("./Login");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Unable to confirm the password change. Please try again.");

            return Page();
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError(
                string.Empty,
                "The API did not respond in time. Please try again.");

            return Page();
        }

        await signIn.SignOutAsync();

        TempData["PasswordChanged"] =
            "Password changed successfully. Please sign in with your new password.";

        return RedirectToPage("./Login");
    }
}