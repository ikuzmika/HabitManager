using System.Net;
using System.Text.Json;
using HabitManager.App.Mapping;
using HabitManager.App.Services.Offline;
using HabitManager.DataModels;
using HabitManager.Domain;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Networking;
using Microsoft.Maui.Dispatching;

namespace HabitManager.App.Services;

public class HabitService(HabitApiClient apiClient)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private List<Habit> _habits = [];
    private string? _owner, _snapshotText;
    private bool _active;
    public string StatusText { get; private set; } = "";
    public event Action? Changed;
    public IReadOnlyList<Habit> Habits => _owner == apiClient.CurrentUserId ? _habits : [];
    public Guid? BlockedHabitId { get; private set; }
    public bool RequiresSignIn { get; private set; }
    
    public bool IsSynchronizing { get; private set; }

    public event Action? SyncActivityChanged;

    private string Account() => !string.IsNullOrWhiteSpace(apiClient.CurrentUserId)
        ? apiClient.CurrentUserId! : throw new InvalidOperationException("Sign in to access habits.");

    public void ClearSessionView()
    {
        _owner = null;
        _habits = [];
        _snapshotText = null;
        BlockedHabitId = null;
        RequiresSignIn = false;
        IsSynchronizing = false;
        StatusText = "";
        Changed?.Invoke();
    }

    private async Task PublishAsync(string user, OfflineHabitStore store, string status, Guid? blocked = null, bool signIn = false)
    {
        var rows = await store.GetHabitsAsync();
        if (rows.Any(h => h.UserId != user)) throw new InvalidDataException("The local account does not match.");
        var text = JsonSerializer.Serialize(rows);
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (apiClient.CurrentUserId != user) return;
            bool different = _owner != user || _snapshotText != text;
            if (!different && StatusText == status && BlockedHabitId == blocked && RequiresSignIn == signIn) return;
            if (different) _habits = rows.Select(HabitMapper.ToDomain).ToList();
            _owner = user;
            _snapshotText = text;
            StatusText = status;
            BlockedHabitId = blocked;
            RequiresSignIn = signIn;
            Changed?.Invoke();
        });
    }

    public async Task InitializeAsync()
    {
        var user = Account();
        await _gate.WaitAsync();
        try
        {
            var store = await OfflineHabitStore.OpenAsync(user);
            if (apiClient.CurrentUserId != user) return;
            if (await store.HasServerSnapshotAsync() || (await store.GetPendingChangesAsync()).Count > 0)
                await PublishAsync(user, store, _owner == user ? StatusText : "Showing saved habits.",
                    _owner == user ? BlockedHabitId : null, _owner == user && RequiresSignIn);
            else
            {
                await SyncCoreImplementationAsync(user, store, CancellationToken.None);
                if (apiClient.CurrentUserId == user && !await store.HasServerSnapshotAsync())
                    throw new InvalidOperationException("No list has been downloaded yet. " + StatusText);
                return;
            }
        }
        finally { _gate.Release(); }
        _ = TrySyncAsync();
    }

    private async Task ChangeAsync(Guid id, Func<HabitDto?, string, (HabitDto, string, object)?> build)
    {
        var user = Account();
        await _gate.WaitAsync();
        try
        {
            var store = await OfflineHabitStore.OpenAsync(user);
            var old = await store.GetHabitAsync(id);
            if (apiClient.CurrentUserId != user || (old is not null && old.UserId != user))
                throw new InvalidOperationException("The signed-in account changed.");
            if (build(old, user) is not { } edit) return;
            await store.SaveLocalChangeAsync(edit.Item1, edit.Item2, edit.Item3);
            await PublishAsync(user, store, "Saved on this device. Waiting to synchronize.");
        }
        finally { _gate.Release(); }
        _ = TrySyncAsync();
    }

    private static Habit Existing(HabitDto? dto) => dto is null
        ? throw new InvalidOperationException("The habit was not found on this device.") : HabitMapper.ToDomain(dto);

    public Task AddAsync(Habit habit) => ChangeAsync(habit.Id, (old, user) =>
    {
        if (habit.UserId != user || habit.Id == Guid.Empty) throw new InvalidOperationException("Invalid habit owner or ID.");
        if (old is not null) return null;
        var dto = HabitMapper.ToDto(habit);
        return (dto, "Create", new CreateHabitRequest { UserId = user, Name = dto.Name,
            Description = dto.Description, Schedule = dto.Schedule });
    });

    public Task UpdateAsync(Guid id, string name, string? description, HabitSchedule schedule) =>
        ChangeAsync(id, (old, _) =>
        {
            var habit = Existing(old);
            habit.Update(name, description);
            habit.ChangeSchedule(schedule);
            var dto = HabitMapper.ToDto(habit);
            return (dto, "Update", new UpdateHabitRequest { Id = id, Name = dto.Name,
                Description = dto.Description, Schedule = dto.Schedule });
        });

    public Task SetArchivedAsync(Guid id, bool isArchived) => ChangeAsync(id, (old, _) =>
    {
        var habit = Existing(old);
        if ((habit.Status == HabitStatus.Archived) == isArchived) return null;
        if (isArchived) habit.Archive(); else habit.Unarchive();
        return (HabitMapper.ToDto(habit), "SetArchived", isArchived);
    });

    public Task CompleteAsync(Guid id, DateOnly date) => ChangeCompletionAsync(id, date, true);
    public Task UndoCompletionAsync(Guid id, DateOnly date) => ChangeCompletionAsync(id, date, false);

    private Task ChangeCompletionAsync(Guid id, DateOnly date, bool done) => ChangeAsync(id, (old, _) =>
    {
        var habit = Existing(old);
        if (date == default) throw new ArgumentException("A completion date is required.");
        if (habit.IsCompletedOn(date) == done) return null;
        if (done) habit.Complete(date); else habit.UndoCompletion(date);
        return (HabitMapper.ToDto(habit), done ? "Complete" : "UndoCompletion", date);
    });

    private static bool Temporary(Exception ex) => ex is HttpRequestException or OperationCanceledException ||
        ex is SyncApiException a && (a.Status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests ||
            (int)a.Status >= 500);

    private async Task SyncCoreAsync(
        string user,
        OfflineHabitStore store,
        CancellationToken ct)
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (apiClient.CurrentUserId != user)
            {
                return;
            }

            IsSynchronizing = true;
            SyncActivityChanged?.Invoke();
        });

        try
        {
            await SyncCoreImplementationAsync(user, store, ct);
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (apiClient.CurrentUserId != user)
                {
                    return;
                }

                IsSynchronizing = false;
                SyncActivityChanged?.Invoke();
            });
        }
    }
    
    private async Task SyncCoreImplementationAsync(string user, OfflineHabitStore store, CancellationToken ct)
    {
        var queue = await store.GetPendingChangesAsync();
        var ack = new List<int>();
        var blocked = new HashSet<string>();
        Guid? first = null;
        string? problem = null;
        try
        {
            foreach (var r in queue)
            {
                if (apiClient.CurrentUserId != user) return;
                if (blocked.Contains(r.HabitId)) continue;
                try
                {
                    await apiClient.SendMobileChangeAsync(user, new MobileChangeRequest(
                        Guid.Parse(r.OperationId), Guid.Parse(r.HabitId), r.Operation, r.PayloadJson), ct);
                    ack.Add(r.Sequence);
                }
                catch (SyncApiException ex) when (ex.Status is HttpStatusCode.BadRequest or HttpStatusCode.NotFound
                    or HttpStatusCode.Conflict or HttpStatusCode.UnprocessableEntity)
                {
                    blocked.Add(r.HabitId);
                    first ??= Guid.Parse(r.HabitId);
                    problem ??= ex.Message;
                }
            }
            if (apiClient.CurrentUserId != user) return;
            var remote = await apiClient.GetMobileSnapshotAsync(user, ct);
            if (remote.Any(h => h.UserId != user)) throw new InvalidDataException("Invalid account in server snapshot.");
            if (apiClient.CurrentUserId != user) return;
            await store.ApplySnapshotAsync(remote, ack);
            await PublishAsync(user, store, first is null ? "Up to date." :
                $"Some changes are still on this device. {problem}", first);
        }
        catch (Exception ex) when (Temporary(ex))
        {
            await PublishAsync(user, store, $"Server unavailable. Pending changes: {queue.Count}.");
        }
        catch (SyncApiException ex) when (ex.Status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            await PublishAsync(user, store, "Sign in again to synchronize. Local changes are saved.", signIn: true);
        }
    }

    // Explicit recovery: called only after the user confirms, and only after a fresh GET succeeds.
    public async Task UseServerVersionAsync(Guid id)
    {
        var user = Account();
        await _gate.WaitAsync();
        try
        {
            if (apiClient.CurrentUserId != user || BlockedHabitId != id) return;
            var store = await OfflineHabitStore.OpenAsync(user);
            var remote = await apiClient.GetMobileSnapshotAsync(user, CancellationToken.None);
            if (remote.Any(h => h.UserId != user)) throw new InvalidDataException("Invalid account in server snapshot.");
            var remove = (await store.GetPendingChangesAsync()).Where(r => r.HabitId == id.ToString()).Select(r => r.Sequence).ToList();
            if (apiClient.CurrentUserId != user) return;
            await store.ApplySnapshotAsync(remote, remove);
            await PublishAsync(user, store, "Server version restored.");
        }
        finally { _gate.Release(); }
        _ = TrySyncAsync();
    }

    public async Task TrySyncAsync()
    {
        var user = apiClient.CurrentUserId;
        if (string.IsNullOrWhiteSpace(user) || !await _gate.WaitAsync(0)) return;
        try
        {
            if (apiClient.CurrentUserId == user)
                await SyncCoreImplementationAsync(user, await OfflineHabitStore.OpenAsync(user), CancellationToken.None);
        }
        catch (Exception ex)
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (apiClient.CurrentUserId != user) return;
                StatusText = $"Synchronization failed: {ex.Message}";
                Changed?.Invoke();
            });
        }
        finally { _gate.Release(); }
    }

    // One foreground worker for the app's main window. Wi-Fi may stay connected while the API restarts.
    public void AttachWindow(Window window)
    {
        var timer = window.Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(20);
        timer.Tick += (_, _) => { if (_active) _ = TrySyncAsync(); };
        void ChangedNetwork(object? sender, ConnectivityChangedEventArgs args)
        {
            if (_active) MainThread.BeginInvokeOnMainThread(() => { _ = TrySyncAsync(); });
        }
        Connectivity.Current.ConnectivityChanged += ChangedNetwork;
        void Start() { _active = true; timer.Start(); _ = TrySyncAsync(); }
        window.Activated += (_, _) => Start();
        window.Resumed += (_, _) => Start();
        window.Stopped += (_, _) => { _active = false; timer.Stop(); };
        window.Destroying += (_, _) =>
        {
            _active = false;
            timer.Stop();
            Connectivity.Current.ConnectivityChanged -= ChangedNetwork;
        };
    }
}
