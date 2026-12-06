using System.Net;
using HabitManager.DataModels;
using HabitManager.Web.Models;
using HabitManager.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HabitManager.Web.Controllers;

[Authorize]
public class HabitsController(HabitApiClient api) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        try
        {
            var habits = await api.GetHabitsAsync(token, cancellationToken);
            return View(habits.Where(h => !h.IsArchived).ToList());
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException)
        {
            ViewData["Error"] = "Unable to load your habits. Please try again.";
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ViewData["Error"] = "The API did not respond in time. Please try again.";
        }

        return View(new List<HabitDto>());
    }

    [HttpGet]
    public async Task<IActionResult> Archived(CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");
        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();
        try
        {
            var habits = await api.GetHabitsAsync(token, cancellationToken);
            return View(habits.Where(h => h.IsArchived).ToList());
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException)
        {
            ViewData["Error"] = "Unable to load archived habits. Please try again.";
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ViewData["Error"] = "The API did not respond in time. Please try again.";
        }
        return View(new List<HabitDto>());
    }
    
    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        try
        {
            var habit = await api.GetHabitAsync(id, token, cancellationToken);

            if (habit is null)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                ViewData["Error"] = "Habit not found.";
                return View();
            }

            return View(habit);
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException)
        {
            ViewData["Error"] = "Could not load this habit. Please try again.";
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ViewData["Error"] = "The API did not respond in time. Please try again.";
        }

        return View();
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View("HabitForm", new HabitFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        HabitFormModel model,
        CancellationToken cancellationToken)
    {
        if (model is { IsDaily: false, Days.Count: 0 })
        {
            ModelState.AddModelError(
                nameof(model.Days), "Select at least one day.");
        }

        if (!ModelState.IsValid)
            return View("HabitForm", model);

        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        var request = new CreateHabitRequest
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim(),
            Schedule = new HabitScheduleDto
            {
                IsDaily = model.IsDaily,
                Days = model.IsDaily ? [] : model.Days.Distinct().ToList()
            }
        };

        try
        {
            var habit = await api.CreateHabitAsync(request, token, cancellationToken);
            return RedirectToAction(nameof(Details), new { id = habit.Id });
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError("", "Check the habit name and schedule.");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(
                "", "Could not confirm that the habit was saved. Check your habit list before trying again.");
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError(
                "", "The API did not respond in time. Check your habit list before trying again.");
        }

        return View("HabitForm", model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        try
        {
            var habit = await api.GetHabitAsync(id, token, cancellationToken);

            if (habit is null)
                return HabitDetailsError(404, "Habit not found.");
            
            if (habit.IsArchived)
            {
                TempData["Error"] = "Archived habits cannot be edited.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var model = new HabitFormModel
            {
                Name = habit.Name,
                Description = habit.Description,
                IsDaily = habit.Schedule.IsDaily,
                Days = habit.Schedule.Days.ToList()
            };

            return View("HabitForm", model);
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException)
        {
            return HabitDetailsError(503, "Could not load this habit for editing.");
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            return HabitDetailsError(504, "The API did not respond in time.");
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        HabitFormModel model,
        CancellationToken cancellationToken)
    {
        if (model is { IsDaily: false, Days.Count: 0 })
            ModelState.AddModelError(nameof(model.Days), "Select at least one day.");

        if (!ModelState.IsValid)
            return View("HabitForm", model);

        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        var request = new UpdateHabitRequest
        {
            Id = id,
            Name = model.Name.Trim(),
            Description = model.Description?.Trim(),
            Schedule = new HabitScheduleDto
            {
                IsDaily = model.IsDaily,
                Days = model.IsDaily ? [] : model.Days.Distinct().ToList()
            }
        };

        try
        {
            var habit = await api.GetHabitAsync(id, token, cancellationToken);
            if (habit is null)
                return HabitDetailsError(404, "Habit not found.");
            
            if (habit.IsArchived)
            {
                TempData["Error"] = "Archived habits cannot be edited.";
                return RedirectToAction(nameof(Details), new { id });
            }
            await api.UpdateHabitAsync(id, request, token, cancellationToken);

            TempData["Success"] = "Habit updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return HabitDetailsError(404, "Habit not found.");
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.BadRequest)
        {
            ModelState.AddModelError("", "Check the habit name and schedule.");
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError("", "Could not confirm that your changes were saved.");
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            ModelState.AddModelError("", "The API did not respond in time.");
        }

        return View("HabitForm", model);
    }

    private IActionResult HabitDetailsError(int statusCode, string message)
    {
        Response.StatusCode = statusCode;
        ViewData["Error"] = message;
        return View("Details");
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(
        Guid id,
        CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        try
        {
            await api.ArchiveHabitAsync(id, token, cancellationToken);

            TempData["Success"] = "Habit archived.";
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return HabitDetailsError(404, "Habit not found.");
        }
        catch (HttpRequestException)
        {
            return HabitDetailsError(
                503, "Could not confirm that the habit was archived. Check your habit list.");
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            return HabitDetailsError(
                504, "The API did not respond in time. Check your habit list.");
        }
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unarchive(
        Guid id,
        CancellationToken cancellationToken)
    {
        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");
        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();
        try
        {
            await api.UnarchiveHabitAsync(id, token, cancellationToken);
            TempData["Success"] = "Habit restored.";
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            TempData["Error"] = "Habit not found.";
        }
        catch (HttpRequestException)
        {
            TempData["Error"] = "Could not confirm that the habit was restored.";
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            TempData["Error"] = "The API did not respond in time.";
        }
        return RedirectToAction(nameof(Archived));
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteToday(
        Guid id,
        DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || date is null)
        {
            TempData["Error"] = "A valid completion date is required.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var selectedDate = date.Value.ToString(
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);

        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        try
        {
            await api.CompleteHabitAsync(
                id, date.Value, token, cancellationToken);

            TempData["Success"] =
                "Habit marked as completed.";
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            TempData["Error"] = "Habit not found.";
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode is HttpStatusCode.BadRequest
                      or HttpStatusCode.Conflict)
        {
            TempData["Error"] =
                "This completion could not be added. Check whether the habit is archived or already completed.";
        }
        catch (HttpRequestException)
        {
            TempData["Error"] =
                "Could not confirm that the completion was saved.";
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            TempData["Error"] =
                "The API did not respond in time.";
        }

        return RedirectToAction(nameof(Details), new
        {
            id,
            date = selectedDate
        });
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UndoCompletion(
        Guid id,
        DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || date is null)
        {
            TempData["Error"] = "A valid completion date is required.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var selectedDate = date.Value.ToString(
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);

        var token = await HttpContext.GetTokenAsync(
            IdentityConstants.ApplicationScheme, "access_token");

        if (string.IsNullOrWhiteSpace(token))
            return await LoginAgainAsync();

        try
        {
            await api.UndoCompletionAsync(
                id, date.Value, token, cancellationToken);

            TempData["Success"] =
                "Habit completion removed.";
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            return await LoginAgainAsync();
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            TempData["Error"] =
                "Habit or completion not found.";
        }
        catch (HttpRequestException)
        {
            TempData["Error"] =
                "Could not confirm that the completion was removed.";
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            TempData["Error"] =
                "The API did not respond in time.";
        }

        return RedirectToAction(nameof(Details), new
        {
            id,
            date = selectedDate
        });
    }

    private async Task<IActionResult> LoginAgainAsync()
    {
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);

        return RedirectToPage("/Account/Login", new
        {
            area = "Identity",
            returnUrl = Url.Action(nameof(Index), "Habits")
        });
    }
}