using System.Collections.Immutable;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.Domain.Days;

public sealed record MigrationSnapshot(
    Guid Id,
    DayId SourceDayId,
    DayId TargetDayId,
    DateTimeOffset CreatedAtUtc,
    ImmutableList<WorkTask> Tasks,
    ImmutableList<TimeEntry> TimeEntries,
    ImmutableList<TaskId> MigratedTaskIds,
    ImmutableList<TaskId> LeftBehindTaskIds,
    ImmutableList<TaskId> CompletedTaskIds);