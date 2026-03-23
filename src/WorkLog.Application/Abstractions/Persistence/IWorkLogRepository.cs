using WorkLog.Domain.Days;

namespace WorkLog.Application.Abstractions.Persistence;

public interface IWorkLogRepository
{
    ValueTask InitializeAsync(CancellationToken cancellationToken = default);

    ValueTask<DayWorkspace?> GetDayWorkspaceAsync(DayId dayId, CancellationToken cancellationToken = default);

    ValueTask<IReadOnlyList<DayWorkspace>> ListDayWorkspacesAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);

    ValueTask SaveDayWorkspaceAsync(DayWorkspace workspace, CancellationToken cancellationToken = default);

    ValueTask SaveMigrationSnapshotAsync(MigrationSnapshot snapshot, CancellationToken cancellationToken = default);
}