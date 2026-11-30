using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HabitManager.DataModels;
using Microsoft.Maui.Storage;
using SQLite;

namespace HabitManager.App.Services.Offline;

[Table("Habits")]
public sealed class LocalHabitRow
{
    [PrimaryKey] public string HabitId { get; set; } = "";
    public string HabitJson { get; set; } = "";
}

[Table("CacheState")]
public sealed class CacheStateRow
{
    [PrimaryKey] public int Id { get; set; }
}

[Table("PendingChanges")]
public sealed class PendingChangeRow
{
    [PrimaryKey, AutoIncrement] public int Sequence { get; set; }
    [Unique] public string OperationId { get; set; } = "";
    public string HabitId { get; set; } = "";
    public string Operation { get; set; } = "";
    public string PayloadJson { get; set; } = "";
}

public sealed class OfflineHabitStore
{
    private readonly SQLiteAsyncConnection _db;
    private OfflineHabitStore(SQLiteAsyncConnection db) => _db = db;

    public static async Task<OfflineHabitStore> OpenAsync(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(userId)));
        var db = new SQLiteAsyncConnection(Path.Combine(FileSystem.AppDataDirectory, $"habits-{key}.db3"));
        await db.CreateTableAsync<LocalHabitRow>();
        await db.CreateTableAsync<PendingChangeRow>();
        await db.CreateTableAsync<CacheStateRow>();
        return new(db);
    }

    private static LocalHabitRow Row(HabitDto h) =>
        new() { HabitId = h.Id.ToString(), HabitJson = JsonSerializer.Serialize(h) };

    private static HabitDto Read(LocalHabitRow r) =>
        JsonSerializer.Deserialize<HabitDto>(r.HabitJson)
        ?? throw new InvalidDataException("A saved habit is invalid.");

    public async Task<List<HabitDto>> GetHabitsAsync() =>
        (await _db.Table<LocalHabitRow>().ToListAsync()).Select(Read)
        .OrderBy(h => h.CreatedAt).ThenBy(h => h.Id).ToList();

    public async Task<HabitDto?> GetHabitAsync(Guid id) =>
        await _db.FindAsync<LocalHabitRow>(id.ToString()) is { } row ? Read(row) : null;

    public Task<List<PendingChangeRow>> GetPendingChangesAsync() =>
        _db.Table<PendingChangeRow>().OrderBy(c => c.Sequence).ToListAsync();

    public async Task<bool> HasServerSnapshotAsync() =>
        await _db.FindAsync<CacheStateRow>(1) is not null;

    public Task SaveLocalChangeAsync<T>(HabitDto habit, string operation, T payload)
    {
        var row = Row(habit);
        var change = new PendingChangeRow { OperationId = Guid.NewGuid().ToString(),
            HabitId = row.HabitId, Operation = operation, PayloadJson = JsonSerializer.Serialize(payload) };
        return _db.RunInTransactionAsync(c => { c.InsertOrReplace(row); c.Insert(change); });
    }

    // Keep receipts locally until the refreshed server snapshot has ALSO been written.
    public Task ApplySnapshotAsync(List<HabitDto> habits, List<int> acknowledged)
    {
        var rows = habits.Select(Row).ToList();
        return _db.RunInTransactionAsync(c =>
        {
            foreach (var seq in acknowledged) c.Delete<PendingChangeRow>(seq);
            var keep = c.Table<PendingChangeRow>().ToList().Select(x => x.HabitId).ToHashSet();
            foreach (var old in c.Table<LocalHabitRow>().ToList())
                if (!keep.Contains(old.HabitId)) c.Delete<LocalHabitRow>(old.HabitId);
            foreach (var row in rows)
                if (!keep.Contains(row.HabitId)) c.InsertOrReplace(row);
            c.InsertOrReplace(new CacheStateRow { Id = 1 });
        });
    }
}

