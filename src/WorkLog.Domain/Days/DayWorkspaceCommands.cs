using System.Collections.Immutable;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.Domain.Days;

public static class DayWorkspaceCommands
{
    public static DayWorkspace CreateTask(
        DayWorkspace workspace,
        string title,
        DateTimeOffset occurredAtUtc,
        string? projectSlug = null,
        bool isBillable = true,
        ImmutableList<string>? tags = null)
    {
        var task = WorkTask.Create(title, occurredAtUtc, projectSlug, isBillable, tags);

        return workspace with
        {
            Tasks = workspace.Tasks.Add(task),
        };
    }

    public static DayWorkspace AssignTaskProject(DayWorkspace workspace, TaskId taskId, string? projectSlug, DateTimeOffset occurredAtUtc)
    {
        return workspace with
        {
            Tasks = ReplaceTask(workspace.Tasks, RequireTask(workspace, taskId).AssignProject(projectSlug, occurredAtUtc)),
        };
    }

    public static DayWorkspace ReplaceTaskTags(DayWorkspace workspace, TaskId taskId, ImmutableList<string> tags, DateTimeOffset occurredAtUtc)
    {
        return workspace with
        {
            Tasks = ReplaceTask(workspace.Tasks, RequireTask(workspace, taskId).ReplaceTags(tags, occurredAtUtc)),
        };
    }

    public static DayWorkspace AddTaskDependency(DayWorkspace workspace, TaskId taskId, TaskId dependencyId, DateTimeOffset occurredAtUtc)
    {
        return workspace with
        {
            Tasks = ReplaceTask(workspace.Tasks, RequireTask(workspace, taskId).AddDependency(dependencyId, occurredAtUtc)),
        };
    }

    public static DayWorkspace LogTimeEntry(
        DayWorkspace workspace,
        string title,
        long durationSeconds,
        DateTimeOffset occurredAtUtc,
        TaskId? taskId = null,
        string? projectSlug = null,
        bool isBillable = true,
        ImmutableList<string>? tags = null)
    {
        var timeEntry = new TimeEntry(
            TimeEntryId.New(),
            workspace.DayId,
            taskId,
            title,
            durationSeconds,
            isBillable,
            projectSlug,
            tags ?? ImmutableList<string>.Empty,
            null,
            TimeEntryState.Logged,
            occurredAtUtc);

        return workspace with
        {
            TimeEntries = workspace.TimeEntries.Add(timeEntry),
        };
    }

    public static DayWorkspace CompleteTask(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc)
    {
        return workspace with
        {
            Tasks = ReplaceTask(workspace.Tasks, RequireTask(workspace, taskId).Complete(occurredAtUtc)),
        };
    }

    public static DayWorkspace BlockTask(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc)
    {
        return workspace with
        {
            Tasks = ReplaceTask(workspace.Tasks, RequireTask(workspace, taskId).Block(occurredAtUtc)),
        };
    }

    public static DayWorkspace CarryForwardTasks(
        DayWorkspace sourceWorkspace,
        DayId targetDayId,
        IReadOnlyDictionary<TaskId, CarryForwardDecision> decisions,
        DateTimeOffset occurredAtUtc)
    {
        var migrationItems = sourceWorkspace.Tasks
            .Where(task => task.State is not TaskState.Completed and not TaskState.Archived)
            .Select(task => new MigrationReviewItem(task, GetDecision(task, decisions)))
            .ToImmutableList();

        var carriedTasks = sourceWorkspace.Tasks
            .Where(task => task.State is not TaskState.Completed and not TaskState.Archived)
            .Where(task => GetDecision(task, decisions) != CarryForwardDecision.LeaveBehind)
            .Select(task => ApplyDecision(task, GetDecision(task, decisions), occurredAtUtc))
            .ToImmutableList();

        return new DayWorkspace(
            targetDayId,
            carriedTasks,
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false)
        {
            MigrationItems = migrationItems,
        };
    }

    public static DayWorkspace UpdateMigrationDecision(
        DayWorkspace workspace,
        TaskId taskId,
        CarryForwardDecision decision,
        DateTimeOffset occurredAtUtc)
    {
        var item = workspace.MigrationItems.SingleOrDefault(candidate => candidate.Task.Id == taskId)
            ?? throw new InvalidOperationException($"Migration item for task '{taskId}' was not found.");

        var updatedItems = workspace.MigrationItems.Replace(item, item with { Decision = decision });
        var updatedTasks = workspace.Tasks.RemoveAll(task => task.Id == taskId);

        if (decision != CarryForwardDecision.LeaveBehind)
        {
            var taskToInclude = ApplyDecision(item.Task, decision, occurredAtUtc);
            updatedTasks = updatedTasks.Add(taskToInclude);
        }

        return workspace with
        {
            Tasks = updatedTasks,
            MigrationItems = updatedItems,
        };
    }

    public static DayWorkspace ConfirmMigrationReview(DayWorkspace workspace, string standupPreview)
    {
        return workspace with
        {
            MigrationReviewed = true,
            StandupPreview = standupPreview,
        };
    }

    public static DayWorkspace SetStandupPreview(DayWorkspace workspace, string standupPreview)
    {
        return workspace with
        {
            StandupPreview = standupPreview,
        };
    }

    private static CarryForwardDecision GetDecision(WorkTask task, IReadOnlyDictionary<TaskId, CarryForwardDecision> decisions)
    {
        if (decisions.TryGetValue(task.Id, out var decision))
        {
            return decision;
        }

        return task.State == TaskState.Blocked
            ? CarryForwardDecision.KeepBlocked
            : CarryForwardDecision.CarryForward;
    }

    private static WorkTask ApplyDecision(WorkTask task, CarryForwardDecision decision, DateTimeOffset occurredAtUtc)
    {
        return decision switch
        {
            CarryForwardDecision.KeepBlocked => task.Block(occurredAtUtc),
            _ => task with { UpdatedAtUtc = occurredAtUtc },
        };
    }

    private static WorkTask RequireTask(DayWorkspace workspace, TaskId taskId)
    {
        return workspace.Tasks.SingleOrDefault(task => task.Id == taskId)
            ?? throw new InvalidOperationException($"Task '{taskId}' was not found.");
    }

    private static ImmutableList<WorkTask> ReplaceTask(ImmutableList<WorkTask> tasks, WorkTask updatedTask)
    {
        var index = tasks.FindIndex(task => task.Id == updatedTask.Id);

        if (index < 0)
        {
            throw new InvalidOperationException($"Task '{updatedTask.Id}' was not found.");
        }

        return tasks.SetItem(index, updatedTask);
    }
}