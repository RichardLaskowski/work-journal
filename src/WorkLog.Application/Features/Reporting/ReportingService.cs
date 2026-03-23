using System.Collections.Immutable;
using WorkLog.Application.Abstractions.Persistence;
using WorkLog.Domain.Days;

namespace WorkLog.Application.Features.Reporting;

public sealed class ReportingService : IReportingService
{
    private readonly IWorkLogRepository repository;

    public ReportingService(IWorkLogRepository repository)
    {
        this.repository = repository;
    }

    public async ValueTask<ReportingResult> GetReportAsync(ReportingQuery query, CancellationToken cancellationToken = default)
    {
        await repository.InitializeAsync(cancellationToken);

        var (startDate, endDate) = ResolveRange(query.FocusDate, query.RangeKind);
        var workspaces = await repository.ListDayWorkspacesAsync(startDate, endDate, cancellationToken);

        var entries = workspaces
            .SelectMany(workspace => workspace.TimeEntries.Select(entry => new ReportingEntry(
                workspace.DayId.Value,
                entry.Title,
                entry.ProjectSlug,
                entry.DurationSeconds / 60,
                entry.IsBillable,
                entry.Tags)))
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Title)
            .ToImmutableList();

        var availableProjects = entries
            .Select(entry => entry.ProjectSlug)
            .Where(project => !string.IsNullOrWhiteSpace(project))
            .Select(project => project!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToImmutableList();

        var filteredEntries = entries
            .Where(entry => !query.BillableOnly || entry.IsBillable)
            .Where(entry => string.IsNullOrWhiteSpace(query.ProjectSlug) || string.Equals(entry.ProjectSlug, query.ProjectSlug, StringComparison.OrdinalIgnoreCase))
            .ToImmutableList();

        var projectSummaries = filteredEntries
            .GroupBy(entry => string.IsNullOrWhiteSpace(entry.ProjectSlug) ? "unassigned" : entry.ProjectSlug!, StringComparer.OrdinalIgnoreCase)
            .Select(group => new ReportingProjectSummary(
                group.Key,
                group.Sum(entry => entry.Minutes),
                group.Where(entry => entry.IsBillable).Sum(entry => entry.Minutes),
                group.Count(),
                group.SelectMany(entry => entry.Tags)
                    .GroupBy(tag => tag, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(tagGroup => tagGroup.Count())
                    .ThenBy(tagGroup => tagGroup.Key, StringComparer.OrdinalIgnoreCase)
                    .Take(3)
                    .Select(tagGroup => tagGroup.Key)
                    .ToImmutableList()))
            .OrderByDescending(summary => summary.TotalMinutes)
            .ThenBy(summary => summary.ProjectSlug, StringComparer.OrdinalIgnoreCase)
            .ToImmutableList();

        var buckets = BuildBuckets(filteredEntries, query.RangeKind);

        return new ReportingResult(
            startDate,
            endDate,
            query.RangeKind,
            filteredEntries.Sum(entry => entry.Minutes),
            filteredEntries.Where(entry => entry.IsBillable).Sum(entry => entry.Minutes),
            availableProjects,
            projectSummaries,
            buckets);
    }

    private static ImmutableList<ReportingBucket> BuildBuckets(ImmutableList<ReportingEntry> entries, ReportingRangeKind rangeKind)
    {
        return rangeKind switch
        {
            ReportingRangeKind.Month => entries
                .GroupBy(entry => StartOfWeek(entry.Date))
                .OrderBy(group => group.Key)
                .Select(group => new ReportingBucket(
                    $"Week of {group.Key:MMM d}",
                    group.Sum(entry => entry.Minutes),
                    BuildDaySummaries(group)))
                .ToImmutableList(),
            _ => BuildDaySummaries(entries)
                .Select(day => new ReportingBucket(day.Label, day.TotalMinutes, ImmutableList.Create(day)))
                .ToImmutableList(),
        };
    }

    private static ImmutableList<ReportingDaySummary> BuildDaySummaries(IEnumerable<ReportingEntry> entries)
    {
        return entries
            .GroupBy(entry => entry.Date)
            .OrderBy(group => group.Key)
            .Select(group => new ReportingDaySummary(
                group.Key,
                group.Key.ToString("dddd, MMM d"),
                group.Sum(entry => entry.Minutes),
                group.Where(entry => entry.IsBillable).Sum(entry => entry.Minutes),
                group.OrderBy(entry => entry.Title).ToImmutableList()))
            .ToImmutableList();
    }

    private static (DateOnly StartDate, DateOnly EndDate) ResolveRange(DateOnly focusDate, ReportingRangeKind rangeKind)
    {
        return rangeKind switch
        {
            ReportingRangeKind.Day => (focusDate, focusDate),
            ReportingRangeKind.Week => ResolveWeekRange(focusDate),
            ReportingRangeKind.Month => ResolveMonthRange(focusDate),
            _ => (focusDate, focusDate),
        };
    }

    private static (DateOnly StartDate, DateOnly EndDate) ResolveWeekRange(DateOnly focusDate)
    {
        var delta = ((int)focusDate.DayOfWeek + 6) % 7;
        var start = focusDate.AddDays(-delta);
        return (start, start.AddDays(6));
    }

    private static (DateOnly StartDate, DateOnly EndDate) ResolveMonthRange(DateOnly focusDate)
    {
        var start = new DateOnly(focusDate.Year, focusDate.Month, 1);
        return (start, start.AddMonths(1).AddDays(-1));
    }

    private static DateOnly StartOfWeek(DateOnly date)
    {
        var delta = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-delta);
    }
}