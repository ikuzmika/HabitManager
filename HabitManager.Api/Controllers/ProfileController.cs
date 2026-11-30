using HabitManager.DataModels;
using HabitManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HabitManager.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public class ProfileController(UserManager<ApplicationUser> userManager)
    : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<UserProfileDto>> GetMe()
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(new UserProfileDto { Nickname = user.Nickname, UserId = user.Id });
    }
}