using System.Collections.Immutable;
using WorkLog.Application.Abstractions.Persistence;
using WorkLog.Application.Features.Reporting;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.Application.Tests;

public sealed class ReportingServiceTests
{
    [Fact]
    public async Task GetReportAsync_WeekRange_GroupsEntriesByDayAndProject()
    {
        var repository = new FakeWorkLogRepository([
            CreateWorkspace(new DateOnly(2026, 3, 23), ("API audit", 90, true, "platform", ["backend"])),
            CreateWorkspace(new DateOnly(2026, 3, 24), ("Stand-up notes", 30, false, "worklog", ["writing"])),
            CreateWorkspace(new DateOnly(2026, 3, 25), ("CSV review", 45, true, "platform", ["ops"]))
        ]);
        var service = new ReportingService(repository);

        var result = await service.GetReportAsync(new ReportingQuery(new DateOnly(2026, 3, 25), ReportingRangeKind.Week, null, false));

        Assert.Equal(165, result.TotalMinutes);
        Assert.Equal(135, result.BillableMinutes);
        Assert.Equal(["platform", "worklog"], result.AvailableProjects);
        Assert.Equal(3, result.Buckets.Count);
        Assert.Equal("platform", result.ProjectSummaries[0].ProjectSlug);
        Assert.Equal(135, result.ProjectSummaries[0].TotalMinutes);
    }

    [Fact]
    public async Task GetReportAsync_MonthRange_GroupsEntriesByWeekAndRespectsFilters()
    {
        var repository = new FakeWorkLogRepository([
            CreateWorkspace(new DateOnly(2026, 3, 3), ("Sprint planning", 60, false, "worklog", ["planning"])),
            CreateWorkspace(new DateOnly(2026, 3, 10), ("API audit", 120, true, "platform", ["backend"])),
            CreateWorkspace(new DateOnly(2026, 3, 17), ("API follow-up", 30, true, "platform", ["backend"]))
        ]);
        var service = new ReportingService(repository);

        var result = await service.GetReportAsync(new ReportingQuery(new DateOnly(2026, 3, 17), ReportingRangeKind.Month, "platform", true));

        Assert.Equal(150, result.TotalMinutes);
        Assert.All(result.Buckets, bucket => Assert.StartsWith("Week of", bucket.Label));
        Assert.Single(result.ProjectSummaries);
        Assert.Equal("platform", result.ProjectSummaries[0].ProjectSlug);
    }

    private static DayWorkspace CreateWorkspace(DateOnly day, params (string Title, long Minutes, bool IsBillable, string ProjectSlug, string[] Tags)[] entries)
    {
        return new DayWorkspace(
            new DayId(day),
            ImmutableList.Create(WorkTask.Create($"Task {day}", DateTimeOffset.UtcNow, entries[0].ProjectSlug, entries[0].IsBillable)),
            entries.Select(entry => new TimeEntry(
                TimeEntryId.New(),
                new DayId(day),
                null,
                entry.Title,
                entry.Minutes * 60,
                entry.IsBillable,
                entry.ProjectSlug,
                entry.Tags.ToImmutableList(),
                null,
                TimeEntryState.Logged,
                DateTimeOffset.UtcNow)).ToImmutableList(),
            ImmutableList<WorkSession>.Empty,
            false);
    }

    private sealed class FakeWorkLogRepository : IWorkLogRepository
    {
        private readonly IReadOnlyList<DayWorkspace> workspaces;

        public FakeWorkLogRepository(IReadOnlyList<DayWorkspace> workspaces)
        {
            this.workspaces = workspaces;
        }

        public ValueTask InitializeAsync(CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask<DayWorkspace?> GetDayWorkspaceAsync(DayId dayId, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(workspaces.SingleOrDefault(workspace => workspace.DayId == dayId));
        }

        public ValueTask<IReadOnlyList<DayWorkspace>> ListDayWorkspacesAsync(DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult<IReadOnlyList<DayWorkspace>>(workspaces.Where(workspace => workspace.DayId.Value >= startDate && workspace.DayId.Value <= endDate).ToList());
        }

        public ValueTask SaveDayWorkspaceAsync(DayWorkspace workspace, CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask SaveMigrationSnapshotAsync(MigrationSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            return ValueTask.CompletedTask;
        }
    }
}