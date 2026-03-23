using System.Text.Json;
using WorkLog.Application.Abstractions.Persistence;
using WorkLog.Domain.Days;

namespace WorkLog.Infrastructure.Persistence.IndexedDb;

public sealed class IndexedDbWorkLogRepository : IWorkLogRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly IIndexedDbKeyValueStore keyValueStore;

    public IndexedDbWorkLogRepository(IIndexedDbKeyValueStore keyValueStore)
    {
        this.keyValueStore = keyValueStore;
    }

    public ValueTask InitializeAsync(CancellationToken cancellationToken = default)
    {
        return keyValueStore.InitializeAsync(cancellationToken);
    }

    public async ValueTask<DayWorkspace?> GetDayWorkspaceAsync(DayId dayId, CancellationToken cancellationToken = default)
    {
        var payload = await keyValueStore.GetStringAsync(GetWorkspaceKey(dayId), cancellationToken);

        return payload is null
            ? null
            : JsonSerializer.Deserialize<DayWorkspace>(payload, SerializerOptions);
    }

    public async ValueTask<IReadOnlyList<DayWorkspace>> ListDayWorkspacesAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        var keys = await keyValueStore.ListKeysAsync("workspace:", cancellationToken);
        var matchingKeys = keys
            .Select(key => new { Key = key, Day = ParseWorkspaceDay(key) })
            .Where(candidate => candidate.Day is not null && candidate.Day.Value >= startDate && candidate.Day.Value <= endDate)
            .OrderBy(candidate => candidate.Day)
            .Select(candidate => candidate.Key)
            .ToList();

        var workspaces = new List<DayWorkspace>(matchingKeys.Count);

        foreach (var key in matchingKeys)
        {
            var payload = await keyValueStore.GetStringAsync(key, cancellationToken);

            if (payload is null)
            {
                continue;
            }

            var workspace = JsonSerializer.Deserialize<DayWorkspace>(payload, SerializerOptions);

            if (workspace is not null)
            {
                workspaces.Add(workspace);
            }
        }

        return workspaces;
    }

    public ValueTask SaveDayWorkspaceAsync(DayWorkspace workspace, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(workspace, SerializerOptions);

        return keyValueStore.SetStringAsync(GetWorkspaceKey(workspace.DayId), payload, cancellationToken);
    }

    public ValueTask SaveMigrationSnapshotAsync(MigrationSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(snapshot, SerializerOptions);

        return keyValueStore.SetStringAsync(GetSnapshotKey(snapshot.Id), payload, cancellationToken);
    }

    private static string GetWorkspaceKey(DayId dayId)
    {
        return $"workspace:{dayId}";
    }

    private static string GetSnapshotKey(Guid snapshotId)
    {
        return $"snapshot:{snapshotId:N}";
    }

    private static DateOnly? ParseWorkspaceDay(string key)
    {
        if (!key.StartsWith("workspace:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return DateOnly.TryParse(key[10..], out var parsedDate)
            ? parsedDate
            : null;
    }
}