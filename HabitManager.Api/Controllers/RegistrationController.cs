using HabitManager.DataModels;
using HabitManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HabitManager.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public sealed class RegistrationController(
    UserManager<ApplicationUser> userManager)
    : ControllerBase
{
    [HttpPost("register-with-nickname")]
    public async Task<IActionResult> Register(
        RegisterAccountRequest request)
    {
        string nickname = request.Nickname.Trim();
        string email = request.Email.Trim();

        if (string.IsNullOrWhiteSpace(nickname))
        {
            ModelState.AddModelError(
                nameof(request.Nickname),
                "Enter a nickname.");

            return ValidationProblem(ModelState);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            Nickname = nickname
        };

        IdentityResult result =
            await userManager.CreateAsync(
                user,
                request.Password);

        if (result.Succeeded)
        {
            return StatusCode(
                StatusCodes.Status201Created);
        }

        var errors = result.Errors.ToList();

        if (errors.Any(error =>
                error.Code is "DuplicateUserName"
                    or "DuplicateEmail"))
        {
            return Conflict(
                new ValidationProblemDetails(
                    new Dictionary<string, string[]>
                    {
                        ["Email"] =
                        [
                            "An account with this email address already exists."
                        ]
                    })
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Registration failed."
                });
        }

        var validationErrors = errors
            .GroupBy(error => error.Code)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(error => error.Description)
                    .ToArray());

        return BadRequest(
            new ValidationProblemDetails(validationErrors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Registration failed."
            });
    }
}