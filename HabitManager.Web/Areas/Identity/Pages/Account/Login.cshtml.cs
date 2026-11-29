using System.ComponentModel.DataAnnotations;
using HabitManager.Infrastructure.Identity;
using HabitManager.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HabitManager.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(
    HabitApiClient api,
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : PageModel
{
    [BindProperty, Required, EmailAddress]
    public string Email { get; set; } = "";

    [BindProperty, Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync(
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return Page();

        try
        {
            var email = Email.Trim();
            var login = await api.LoginAsync(email, Password, cancellationToken);

            if (login is null || string.IsNullOrWhiteSpace(login.AccessToken))
            {
                ModelState.AddModelError("", "Unable to log in. Please check your email address and password.");
                return Page();
            }

            // Identity veidnē e-pasts ir arī lietotājvārds.
            var user = await users.FindByNameAsync(email);
            if (user is null)
            {
                ModelState.AddModelError("", "This account could not be found in the web app.");
                return Page();
            }

            var properties = new AuthenticationProperties
            {
                IsPersistent = false,
                AllowRefresh = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(login.ExpiresIn)
            };

            properties.StoreTokens([
                new AuthenticationToken
                {
                    Name = "access_token",
                    Value = login.AccessToken
                }
            ]);

            await signIn.SignInAsync(user, properties);

            return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "~/");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError("", "Unable to connect to the API. Please check that HabitManager.Api is working.");
            return Page();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError("", "The API did not respond in time. Please try again.");
            return Page();
        }
    }
}