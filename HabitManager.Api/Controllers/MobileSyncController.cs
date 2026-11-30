using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HabitManager.Api.Mapping;
using HabitManager.Application.Services;
using HabitManager.DataModels;
using HabitManager.Domain;
using HabitManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HabitManager.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/mobile-sync")]
public sealed class MobileSyncController(HabitDbContext db, HabitApplicationService service) : ControllerBase
{
    private string? Account => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool Matches(string user) =>
        Request.Headers["X-Habit-Account"].ToString() == user;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [HttpGet]
    public async Task<ActionResult<List<HabitDto>>> Get(CancellationToken ct)
    {
        if (Account is not string user || !Matches(user)) return Unauthorized();
        // Read the list first: a concurrently committed create must have a visible alias.
        var habits = (await service.GetAllAsync(user, ct)).Select(HabitApiMapper.ToDto).ToList();
        var aliases = await db.Set<MobileReceipt>().AsNoTracking()
            .Where(r => r.UserId == user && r.Operation == "Create")
            .ToDictionaryAsync(r => r.ServerHabitId, r => r.ClientHabitId, ct);

        foreach (var habit in habits)
        {
            if (!aliases.TryGetValue(habit.Id, out var localId)) continue;
            habit.Id = localId;
            foreach (var completion in habit.Completions) completion.HabitId = localId;
        }
        return Ok(habits);
    }

    [HttpPost]
    public async Task<IActionResult> Apply(MobileChangeRequest command, CancellationToken ct)
    {
        if (Account is not string user || !Matches(user)) return Unauthorized();
        if (command.OperationId == Guid.Empty || command.HabitId == Guid.Empty ||
            string.IsNullOrWhiteSpace(command.PayloadJson) ||
            command.Operation is not ("Create" or "Update" or "SetArchived" or "Complete" or "UndoCompletion"))
            return BadRequest(new ProblemDetails { Title = "Invalid synchronization command." });

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(command.PayloadJson)));
        IActionResult Replay(MobileReceipt row) =>
            row.UserId == user && row.Operation == command.Operation &&
            row.ClientHabitId == command.HabitId && row.PayloadHash == hash
                ? NoContent() : Conflict(new ProblemDetails { Title = "This operation ID is already in use." });

        var receipts = db.Set<MobileReceipt>();
        var previous = await receipts.AsNoTracking().SingleOrDefaultAsync(r => r.OperationId == command.OperationId, ct);
        if (previous is not null) return Replay(previous);

        // The repository and the receipt must use this same scoped HabitDbContext.
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var alias = await receipts.AsNoTracking().SingleOrDefaultAsync(r => r.UserId == user &&
                r.Operation == "Create" && r.ClientHabitId == command.HabitId, ct);
            var id = alias?.ServerHabitId ?? command.HabitId;
            var receipt = new MobileReceipt { OperationId = command.OperationId, UserId = user,
                ClientHabitId = command.HabitId, ServerHabitId = id, Operation = command.Operation, PayloadHash = hash };
            receipts.Add(receipt);
            await db.SaveChangesAsync(ct); // Reserve the ID before changing the habit.

            switch (command.Operation)
            {
                case "Create":
                {
                    var req = Decode<CreateHabitRequest>(command.PayloadJson);
                    if (req.Schedule is null) return BadRequest(new ProblemDetails { Title = "Schedule is required." });
                    var habit = await service.CreateAsync(user, req.Name, req.Description, HabitApiMapper.ToDomain(req.Schedule), ct);
                    receipt.ServerHabitId = habit.Id;
                    break;
                }
                case "Update":
                {
                    var req = Decode<UpdateHabitRequest>(command.PayloadJson);
                    if (req.Id != command.HabitId || req.Schedule is null)
                        return BadRequest(new ProblemDetails { Title = "Invalid habit ID or schedule." });
                    await service.UpdateAsync(id, user, req.Name, req.Description, HabitApiMapper.ToDomain(req.Schedule), ct);
                    break;
                }
                case "SetArchived":
                {
                    bool target = Decode<bool>(command.PayloadJson);
                    var habit = await service.GetByIdAsync(id, user, ct);
                    if ((habit.Status == HabitStatus.Archived) != target)
                        await service.SetArchivedAsync(id, user, target, ct);
                    break;
                }
                case "Complete":
                case "UndoCompletion":
                {
                    DateOnly date = Decode<DateOnly>(command.PayloadJson);
                    if (date == default) return BadRequest(new ProblemDetails { Title = "Completion date is required." });
                    var habit = await service.GetByIdAsync(id, user, ct);
                    bool completed = habit.IsCompletedOn(date);
                    if (command.Operation == "Complete" && !completed)
                        await service.CompleteAsync(id, user, date, ct);
                    else if (command.Operation == "UndoCompletion" && completed)
                        await service.UndoCompletionAsync(id, user, date, ct);
                    break;
                }
            }
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return NoContent();
        }
        catch (JsonException)
        {
            return BadRequest(new ProblemDetails { Title = "Invalid synchronization payload." });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            var committed = await receipts.AsNoTracking()
                .SingleOrDefaultAsync(r => r.OperationId == command.OperationId, ct);
            return committed is null
                ? Conflict(new ProblemDetails { Title = "A conflicting record already exists." })
                : Replay(committed);
        }
        // An early return or exception disposes the uncommitted transaction.
    }

    private static T Decode<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Json) is T value ? value : throw new JsonException();
}
