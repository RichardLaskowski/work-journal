using System.Collections.Immutable;
using WorkLog.Application.Abstractions.Persistence;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;

namespace WorkLog.Application.Features.Migration;

public sealed class MigrationService : IMigrationService
{
    private readonly IWorkLogRepository repository;

    public MigrationService(IWorkLogRepository repository)
    {
        this.repository = repository;
    }

    public async ValueTask<MigrationResult> EnsureWorkspaceForDayAsync(DayId targetDayId, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken = default)
    {
        await repository.InitializeAsync(cancellationToken);

        var existingWorkspace = await repository.GetDayWorkspaceAsync(targetDayId, cancellationToken);

        if (existingWorkspace is not null)
        {
            return new MigrationResult(existingWorkspace, null, false);
        }

        var sourceDayId = targetDayId.PreviousDay();
        var sourceWorkspace = await repository.GetDayWorkspaceAsync(sourceDayId, cancellationToken);

        if (sourceWorkspace is null)
        {
            var emptyWorkspace = DayWorkspace.CreateEmpty(targetDayId);
            await repository.SaveDayWorkspaceAsync(emptyWorkspace, cancellationToken);

            return new MigrationResult(emptyWorkspace, null, true);
        }

        var snapshot = BuildSnapshot(sourceWorkspace, targetDayId, occurredAtUtc);
        var migratedWorkspace = BuildMigratedWorkspace(sourceWorkspace, targetDayId);

        await repository.SaveMigrationSnapshotAsync(snapshot, cancellationToken);
        await repository.SaveDayWorkspaceAsync(migratedWorkspace, cancellationToken);

        return new MigrationResult(migratedWorkspace, snapshot, true);
    }

    private static MigrationSnapshot BuildSnapshot(DayWorkspace sourceWorkspace, DayId targetDayId, DateTimeOffset occurredAtUtc)
    {
        var migratedTaskIds = sourceWorkspace.Tasks
            .Where(task => task.State is not TaskState.Completed and not TaskState.Archived)
            .Select(task => task.Id)
            .ToImmutableList();

        var leftBehindTaskIds = sourceWorkspace.Tasks
            .Where(task => task.State is TaskState.Archived)
            .Select(task => task.Id)
            .ToImmutableList();

        var completedTaskIds = sourceWorkspace.Tasks
            .Where(task => task.State == TaskState.Completed)
            .Select(task => task.Id)
            .ToImmutableList();

        return new MigrationSnapshot(
            Guid.NewGuid(),
            sourceWorkspace.DayId,
            targetDayId,
            occurredAtUtc,
            sourceWorkspace.Tasks,
            sourceWorkspace.TimeEntries,
            migratedTaskIds,
            leftBehindTaskIds,
            completedTaskIds);
    }

    private static DayWorkspace BuildMigratedWorkspace(DayWorkspace sourceWorkspace, DayId targetDayId)
    {
        return DayWorkspaceCommands.CarryForwardTasks(
            sourceWorkspace,
            targetDayId,
            new Dictionary<TaskId, CarryForwardDecision>(),
            DateTimeOffset.UtcNow);
    }
}