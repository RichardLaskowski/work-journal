using System.Collections.Immutable;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;

namespace WorkLog.Domain.TimeTracking;

public sealed record TimeEntry(
    TimeEntryId Id,
    DayId DayId,
    TaskId? TaskId,
    string Title,
    long DurationSeconds,
    bool IsBillable,
    string? ProjectSlug,
    ImmutableList<string> Tags,
    string? Note,
    TimeEntryState State,
    DateTimeOffset CreatedAtUtc);