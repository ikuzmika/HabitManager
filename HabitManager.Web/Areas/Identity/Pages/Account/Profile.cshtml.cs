using HabitManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HabitManager.Web.Areas.Identity.Pages.Account;

[Authorize]
public class ProfileModel(UserManager<ApplicationUser> userManager) : PageModel
{
    public string? Nickname { get; private set; }
    public string? Email { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
        {
            return Challenge();
        }

        Nickname = user.Nickname?.Trim();
        Email = user.Email;

        return Page();
    }
}