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

        return Ok(ToDto(user));
    }

    [HttpPut("me")]
    public async Task<ActionResult<UserProfileDto>> UpdateMe(
        UpdateProfileRequest request)
    {
        var user = await userManager.GetUserAsync(User);

        if (user is null)
        {
            return Unauthorized();
        }

        string nickname = request.Nickname.Trim();

        if (string.IsNullOrWhiteSpace(nickname))
        {
            return BadRequest(new
            {
                detail = "Enter a nickname."
            });
        }

        user.Nickname = nickname;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                detail = string.Join(
                    " ",
                    result.Errors.Select(error => error.Description))
            });
        }

        return Ok(ToDto(user));
    }

    private static UserProfileDto ToDto(ApplicationUser user)
    {
        return new UserProfileDto
        {
            UserId = user.Id,
            Nickname = user.Nickname,
            Email = user.Email
        };
    }
}