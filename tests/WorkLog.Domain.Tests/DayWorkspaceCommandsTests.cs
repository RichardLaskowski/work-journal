using System.Collections.Immutable;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.Domain.Tests;

public sealed class DayWorkspaceCommandsTests
{
    [Fact]
    public void CreateTask_AddsANotStartedTaskToTheWorkspace()
    {
        var workspace = DayWorkspace.CreateEmpty(new DayId(new DateOnly(2026, 3, 22)));

        var updatedWorkspace = DayWorkspaceCommands.CreateTask(workspace, "Refine reporting", DateTimeOffset.UtcNow, "worklog", false);

        var createdTask = Assert.Single(updatedWorkspace.Tasks);
        Assert.Equal("Refine reporting", createdTask.Title);
        Assert.Equal(TaskState.NotStarted, createdTask.State);
        Assert.Equal("worklog", createdTask.ProjectSlug);
        Assert.False(createdTask.IsBillable);
    }

    [Fact]
    public void CompleteTask_MarksTheSpecifiedTaskAsCompleted()
    {
        var task = WorkTask.Create("Finish migration", DateTimeOffset.UtcNow).Start(DateTimeOffset.UtcNow);
        var workspace = CreateWorkspace(task);

        var updatedWorkspace = DayWorkspaceCommands.CompleteTask(workspace, task.Id, DateTimeOffset.UtcNow);

        Assert.Equal(TaskState.Completed, Assert.Single(updatedWorkspace.Tasks).State);
    }

    [Fact]
    public void BlockTask_MarksTheSpecifiedTaskAsBlocked()
    {
        var task = WorkTask.Create("Await finance", DateTimeOffset.UtcNow);
        var workspace = CreateWorkspace(task);

        var updatedWorkspace = DayWorkspaceCommands.BlockTask(workspace, task.Id, DateTimeOffset.UtcNow);

        Assert.Equal(TaskState.Blocked, Assert.Single(updatedWorkspace.Tasks).State);
    }

    [Fact]
    public void CarryForwardTasks_AppliesDecisionsAndClearsEntriesAndSessions()
    {
        var carryTask = WorkTask.Create("Carry me", DateTimeOffset.UtcNow).Start(DateTimeOffset.UtcNow);
        var blockedTask = WorkTask.Create("Still blocked", DateTimeOffset.UtcNow).Block(DateTimeOffset.UtcNow);
        var leaveTask = WorkTask.Create("Leave behind", DateTimeOffset.UtcNow);
        var completedTask = WorkTask.Create("Done", DateTimeOffset.UtcNow).Complete(DateTimeOffset.UtcNow);

        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 21)),
            ImmutableList.Create(carryTask, blockedTask, leaveTask, completedTask),
            ImmutableList.Create(CreateTimeEntry()),
            ImmutableList.Create(WorkSession.StartNew(carryTask.Id, DateTimeOffset.UtcNow)),
            false);

        var decisions = new Dictionary<TaskId, CarryForwardDecision>
        {
            [leaveTask.Id] = CarryForwardDecision.LeaveBehind,
            [blockedTask.Id] = CarryForwardDecision.KeepBlocked,
        };

        var migratedWorkspace = DayWorkspaceCommands.CarryForwardTasks(
            workspace,
            new DayId(new DateOnly(2026, 3, 22)),
            decisions,
            DateTimeOffset.UtcNow);

        Assert.Equal(new DayId(new DateOnly(2026, 3, 22)), migratedWorkspace.DayId);
        Assert.Empty(migratedWorkspace.TimeEntries);
        Assert.Empty(migratedWorkspace.WorkSessions);
        Assert.Equal(2, migratedWorkspace.Tasks.Count);
        Assert.Equal(3, migratedWorkspace.MigrationItems.Count);
        Assert.Contains(migratedWorkspace.Tasks, task => task.Id == carryTask.Id && task.State == TaskState.InProgress);
        Assert.Contains(migratedWorkspace.Tasks, task => task.Id == blockedTask.Id && task.State == TaskState.Blocked);
        Assert.DoesNotContain(migratedWorkspace.Tasks, task => task.Id == leaveTask.Id);
        Assert.DoesNotContain(migratedWorkspace.Tasks, task => task.Id == completedTask.Id);
        Assert.Contains(migratedWorkspace.MigrationItems, item => item.Task.Id == leaveTask.Id && item.Decision == CarryForwardDecision.LeaveBehind);
    }

    [Fact]
    public void UpdateMigrationDecision_RestoresLeftBehindTaskToWorkspace()
    {
        var task = WorkTask.Create("Restore me", DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList<WorkTask>.Empty,
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false)
        {
            MigrationItems = ImmutableList.Create(new MigrationReviewItem(task, CarryForwardDecision.LeaveBehind)),
        };

        var updatedWorkspace = DayWorkspaceCommands.UpdateMigrationDecision(
            workspace,
            task.Id,
            CarryForwardDecision.CarryForward,
            DateTimeOffset.UtcNow);

        Assert.Contains(updatedWorkspace.Tasks, candidate => candidate.Id == task.Id);
        Assert.Contains(updatedWorkspace.MigrationItems, item => item.Task.Id == task.Id && item.Decision == CarryForwardDecision.CarryForward);
    }

    [Fact]
    public void ConfirmMigrationReview_SetsFlagAndStandupPreview()
    {
        var workspace = DayWorkspace.CreateEmpty(new DayId(new DateOnly(2026, 3, 22)));

        var updatedWorkspace = DayWorkspaceCommands.ConfirmMigrationReview(workspace, "Yesterday: migration. Today: reporting.");

        Assert.True(updatedWorkspace.MigrationReviewed);
        Assert.Equal("Yesterday: migration. Today: reporting.", updatedWorkspace.StandupPreview);
    }

    private static DayWorkspace CreateWorkspace(WorkTask task)
    {
        return new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);
    }

    private static TimeEntry CreateTimeEntry()
    {
        return new TimeEntry(
            TimeEntryId.New(),
            new DayId(new DateOnly(2026, 3, 21)),
            null,
            "Logged work",
            600,
            true,
            "platform",
            ImmutableList<string>.Empty,
            null,
            TimeEntryState.Logged,
            DateTimeOffset.UtcNow);
    }
}