using System.Collections.Immutable;
using WorkLog.Application.Features.QuickCapture;
using WorkLog.Application.Features.TimeTracking;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.Application.Tests;

public sealed class QuickCaptureServiceTests
{
    private readonly QuickCaptureService quickCaptureService = new(new TimerCoordinatorService());

    [Fact]
    public void Preview_TaskCommand_ShowsParsedMetadata()
    {
        var preview = quickCaptureService.Preview("task: refine reporting @worklog #ux nb", DayWorkspace.CreateEmpty(new DayId(new DateOnly(2026, 3, 22))));

        Assert.True(preview.IsValid);
        Assert.Contains("refine reporting", preview.Summary);
        Assert.Contains("@worklog", preview.Summary);
        Assert.Contains("#ux", preview.Summary);
        Assert.Contains("non-billable", preview.Summary);
    }

    [Fact]
    public async Task ExecuteAsync_TaskCommand_CreatesTaskWithMetadata()
    {
        var workspace = DayWorkspace.CreateEmpty(new DayId(new DateOnly(2026, 3, 22)));

        var result = await quickCaptureService.ExecuteAsync(
            workspace,
            "task: refine reporting @worklog #ux nb",
            DateTimeOffset.UtcNow);

        Assert.True(result.Succeeded);
        var task = Assert.Single(result.Workspace.Tasks);
        Assert.Equal("refine reporting", task.Title);
        Assert.Equal("worklog", task.ProjectSlug);
        Assert.False(task.IsBillable);
        Assert.Contains("ux", task.Tags);
    }

    [Fact]
    public async Task ExecuteAsync_StartAndStopCommands_ManageActiveTimerAndEntry()
    {
        var task = WorkTask.Create("API migration audit", DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);

        var startedResult = await quickCaptureService.ExecuteAsync(workspace, "start: API migration audit", new DateTimeOffset(2026, 3, 22, 9, 0, 0, TimeSpan.Zero));
        var stoppedResult = await quickCaptureService.ExecuteAsync(startedResult.Workspace, "stop", new DateTimeOffset(2026, 3, 22, 9, 15, 0, TimeSpan.Zero));

        Assert.True(startedResult.Succeeded);
        Assert.True(stoppedResult.Succeeded);
        Assert.Single(stoppedResult.Workspace.TimeEntries);
        Assert.Equal(TimeEntryState.Logged, stoppedResult.Workspace.TimeEntries[0].State);
    }

    [Fact]
    public async Task ExecuteAsync_TimeCommand_LogsAdHocEntry()
    {
        var workspace = DayWorkspace.CreateEmpty(new DayId(new DateOnly(2026, 3, 22)));

        var result = await quickCaptureService.ExecuteAsync(
            workspace,
            "time: 1h 15m stand-up prep @worklog #writing nb",
            DateTimeOffset.UtcNow);

        Assert.True(result.Succeeded);
        var entry = Assert.Single(result.Workspace.TimeEntries);
        Assert.Equal("stand-up prep", entry.Title);
        Assert.Equal(4500, entry.DurationSeconds);
        Assert.Equal("worklog", entry.ProjectSlug);
        Assert.False(entry.IsBillable);
        Assert.Contains("writing", entry.Tags);
    }

    [Fact]
    public async Task ExecuteAsync_ProjectCommand_ReassignsTaskProject()
    {
        var task = WorkTask.Create("Refine reporting", DateTimeOffset.UtcNow).AssignProject("ops", DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);

        var result = await quickCaptureService.ExecuteAsync(workspace, "project: Refine reporting @worklog", DateTimeOffset.UtcNow);

        Assert.True(result.Succeeded);
        Assert.Equal("worklog", Assert.Single(result.Workspace.Tasks).ProjectSlug);
    }

    [Fact]
    public async Task ExecuteAsync_TagsCommand_ReplacesTaskTags()
    {
        var task = WorkTask.Create("Refine reporting", DateTimeOffset.UtcNow, tags: ImmutableList.Create("legacy"));
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);

        var result = await quickCaptureService.ExecuteAsync(workspace, "tags: Refine reporting #ux #reporting", DateTimeOffset.UtcNow);

        Assert.True(result.Succeeded);
        var updatedTask = Assert.Single(result.Workspace.Tasks);
        Assert.Equal(["ux", "reporting"], updatedTask.Tags);
    }

    [Fact]
    public async Task ExecuteAsync_DependsCommand_LinksTasksByDependency()
    {
        var dependency = WorkTask.Create("Finalize schema", DateTimeOffset.UtcNow);
        var task = WorkTask.Create("Refine reporting", DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task, dependency),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);

        var result = await quickCaptureService.ExecuteAsync(workspace, "depends: Refine reporting -> Finalize schema", DateTimeOffset.UtcNow);

        Assert.True(result.Succeeded);
        var updatedTask = Assert.Single(result.Workspace.Tasks, candidate => candidate.Id == task.Id);
        Assert.Contains(dependency.Id, updatedTask.DependencyIds);
    }

    [Fact]
    public async Task ExecuteAsync_CarryAndLeaveCommands_UpdateMigrationReviewItems()
    {
        var carryTask = WorkTask.Create("Carry me", DateTimeOffset.UtcNow);
        var leaveTask = WorkTask.Create("Leave me", DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(carryTask, leaveTask),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false)
        {
            MigrationItems = ImmutableList.Create(
                new MigrationReviewItem(carryTask, CarryForwardDecision.CarryForward),
                new MigrationReviewItem(leaveTask, CarryForwardDecision.CarryForward)),
        };

        var leftResult = await quickCaptureService.ExecuteAsync(workspace, "leave: Leave me", DateTimeOffset.UtcNow);
        var restoredResult = await quickCaptureService.ExecuteAsync(leftResult.Workspace, "restore: Leave me", DateTimeOffset.UtcNow);

        Assert.True(leftResult.Succeeded);
        Assert.DoesNotContain(leftResult.Workspace.Tasks, task => task.Title == "Leave me");
        Assert.Contains(leftResult.Workspace.MigrationItems, item => item.Task.Title == "Leave me" && item.Decision == CarryForwardDecision.LeaveBehind);
        Assert.True(restoredResult.Succeeded);
        Assert.Contains(restoredResult.Workspace.Tasks, task => task.Title == "Leave me");
    }
}