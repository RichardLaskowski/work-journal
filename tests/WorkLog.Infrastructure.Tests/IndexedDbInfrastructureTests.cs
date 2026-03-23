using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.JSInterop;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;
using WorkLog.Infrastructure.Persistence.IndexedDb;

namespace WorkLog.Infrastructure.Tests;

public sealed class IndexedDbInfrastructureTests
{
    [Fact]
    public async Task Repository_RoundTripsDayWorkspaceThroughKeyValueStore()
    {
        var keyValueStore = new FakeIndexedDbKeyValueStore();
        var repository = new IndexedDbWorkLogRepository(keyValueStore);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(WorkTask.Create("Refine daily page", DateTimeOffset.UtcNow)),
            ImmutableList.Create(CreateTimeEntry()),
            ImmutableList<WorkSession>.Empty,
            false);

        await repository.InitializeAsync();
        await repository.SaveDayWorkspaceAsync(workspace);

        var loadedWorkspace = await repository.GetDayWorkspaceAsync(workspace.DayId);

        Assert.NotNull(loadedWorkspace);
        Assert.Equal(workspace.DayId, loadedWorkspace.DayId);
        Assert.Single(loadedWorkspace.Tasks);
        Assert.Single(loadedWorkspace.TimeEntries);
    }

    [Fact]
    public async Task Repository_SavesSnapshotsUsingStableSnapshotKeys()
    {
        var keyValueStore = new FakeIndexedDbKeyValueStore();
        var repository = new IndexedDbWorkLogRepository(keyValueStore);
        var snapshot = new MigrationSnapshot(
            Guid.Parse("5cb7d72f-f317-4c26-b9f9-06b280688d97"),
            new DayId(new DateOnly(2026, 3, 21)),
            new DayId(new DateOnly(2026, 3, 22)),
            DateTimeOffset.UtcNow,
            ImmutableList<WorkTask>.Empty,
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<TaskId>.Empty,
            ImmutableList<TaskId>.Empty,
            ImmutableList<TaskId>.Empty);

        await repository.SaveMigrationSnapshotAsync(snapshot);

        Assert.Contains("snapshot:5cb7d72ff3174c26b9f906b280688d97", keyValueStore.Keys);
    }

    [Fact]
    public async Task JsIndexedDbKeyValueStore_DelegatesToExpectedJavaScriptFunctions()
    {
        var jsRuntime = new FakeJsRuntime();
        var keyValueStore = new JsIndexedDbKeyValueStore(jsRuntime);

        await keyValueStore.InitializeAsync();
        await keyValueStore.SetStringAsync("workspace:2026-03-22", "payload");
        await keyValueStore.GetStringAsync("workspace:2026-03-22");
        await keyValueStore.ListKeysAsync("workspace:");

        Assert.Equal("WorkLogIndexedDb.initialize", jsRuntime.Invocations[0]);
        Assert.Equal("WorkLogIndexedDb.set", jsRuntime.Invocations[1]);
        Assert.Equal("WorkLogIndexedDb.get", jsRuntime.Invocations[2]);
        Assert.Equal("WorkLogIndexedDb.listKeys", jsRuntime.Invocations[3]);
    }

    [Fact]
    public async Task Repository_ListDayWorkspacesAsync_ReturnsOnlyRequestedRange()
    {
        var keyValueStore = new FakeIndexedDbKeyValueStore();
        var repository = new IndexedDbWorkLogRepository(keyValueStore);

        await repository.SaveDayWorkspaceAsync(CreateWorkspace(new DateOnly(2026, 3, 20)));
        await repository.SaveDayWorkspaceAsync(CreateWorkspace(new DateOnly(2026, 3, 22)));
        await repository.SaveDayWorkspaceAsync(CreateWorkspace(new DateOnly(2026, 3, 25)));

        var workspaces = await repository.ListDayWorkspacesAsync(new DateOnly(2026, 3, 21), new DateOnly(2026, 3, 23));

        var workspace = Assert.Single(workspaces);
        Assert.Equal(new DateOnly(2026, 3, 22), workspace.DayId.Value);
    }

    private static TimeEntry CreateTimeEntry()
    {
        return new TimeEntry(
            TimeEntryId.New(),
            new DayId(new DateOnly(2026, 3, 22)),
            null,
            "Logged entry",
            1800,
            true,
            "worklog",
            ImmutableList<string>.Empty,
            null,
            TimeEntryState.Logged,
            DateTimeOffset.UtcNow);
    }

    private static DayWorkspace CreateWorkspace(DateOnly day)
    {
        return new DayWorkspace(
            new DayId(day),
            ImmutableList.Create(WorkTask.Create($"Task {day}", DateTimeOffset.UtcNow)),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);
    }

    private sealed class FakeIndexedDbKeyValueStore : IIndexedDbKeyValueStore
    {
        private readonly ConcurrentDictionary<string, string> data = new();

        public IReadOnlyCollection<string> Keys => data.Keys.ToArray();

        public ValueTask InitializeAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask<string?> GetStringAsync(string key, CancellationToken cancellationToken = default)
        {
            data.TryGetValue(key, out var value);
            return ValueTask.FromResult<string?>(value);
        }

        public ValueTask<IReadOnlyList<string>> ListKeysAsync(string prefix, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult<IReadOnlyList<string>>(data.Keys.Where(key => key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList());
        }

        public ValueTask SetStringAsync(string key, string value, CancellationToken cancellationToken = default)
        {
            data[key] = value;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakeJsRuntime : IJSRuntime
    {
        public List<string> Invocations { get; } = new();

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            Invocations.Add(identifier);
            return ValueTask.FromResult(default(TValue)!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            Invocations.Add(identifier);
            return ValueTask.FromResult(default(TValue)!);
        }
    }
}