using System.Collections.Immutable;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.Domain.Days;

public sealed record DayWorkspace(
    DayId DayId,
    ImmutableList<WorkTask> Tasks,
    ImmutableList<TimeEntry> TimeEntries,
    ImmutableList<WorkSession> WorkSessions,
    bool MigrationReviewed)
{
    public ImmutableList<MigrationReviewItem> MigrationItems { get; init; } = ImmutableList<MigrationReviewItem>.Empty;

    public string? StandupPreview { get; init; }

    public static DayWorkspace CreateEmpty(DayId dayId)
    {
        return new DayWorkspace(
            dayId,
            ImmutableList<WorkTask>.Empty,
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);
    }
}