using System.ComponentModel.DataAnnotations;
using HabitManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HabitManager.Web.Areas.Identity.Pages.Account;

[Authorize]
public class ProfileModel(
    UserManager<ApplicationUser> userManager) : PageModel
{
    [BindProperty]
    [Required(ErrorMessage = "Enter a nickname.")]
    [StringLength(30,
        ErrorMessage = "Nickname must be 30 characters or fewer.")]
    public string Nickname { get; set; } = string.Empty;

    public string? Email { get; private set; }

    public string? SavedNickname { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
        {
            return Challenge();
        }

        Nickname = user.Nickname?.Trim() ?? string.Empty;
        SavedNickname = Nickname;
        Email = user.Email;

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
        {
            return Challenge();
        }

        Email = user.Email;
        SavedNickname = user.Nickname?.Trim();

        if (!ModelState.IsValid)
        {
            return Page();
        }

        user.Nickname = Nickname.Trim();

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return Page();
        }

        TempData["Success"] = "Profile updated successfully.";

        return RedirectToPage();
    }
}