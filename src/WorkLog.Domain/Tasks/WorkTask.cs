using System.Collections.Immutable;

namespace WorkLog.Domain.Tasks;

public sealed record WorkTask(
    TaskId Id,
    string Title,
    string? Note,
    string? ProjectSlug,
    ImmutableList<string> Tags,
    ImmutableList<TaskId> DependencyIds,
    bool IsBillable,
    TaskState State,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc)
{
    public WorkTask Start(DateTimeOffset updatedAtUtc)
    {
        return this with
        {
            State = TaskState.InProgress,
            UpdatedAtUtc = updatedAtUtc,
        };
    }

    public WorkTask Block(DateTimeOffset updatedAtUtc)
    {
        return this with
        {
            State = TaskState.Blocked,
            UpdatedAtUtc = updatedAtUtc,
        };
    }

    public WorkTask Complete(DateTimeOffset updatedAtUtc)
    {
        return this with
        {
            State = TaskState.Completed,
            UpdatedAtUtc = updatedAtUtc,
        };
    }

    public WorkTask MarkMigrated(DateTimeOffset updatedAtUtc)
    {
        return this with
        {
            State = TaskState.Migrated,
            UpdatedAtUtc = updatedAtUtc,
        };
    }

    public WorkTask AssignProject(string? projectSlug, DateTimeOffset updatedAtUtc)
    {
        return this with
        {
            ProjectSlug = string.IsNullOrWhiteSpace(projectSlug) ? null : projectSlug,
            UpdatedAtUtc = updatedAtUtc,
        };
    }

    public WorkTask ReplaceTags(ImmutableList<string> tags, DateTimeOffset updatedAtUtc)
    {
        return this with
        {
            Tags = tags,
            UpdatedAtUtc = updatedAtUtc,
        };
    }

    public WorkTask AddDependency(TaskId dependencyId, DateTimeOffset updatedAtUtc)
    {
        if (DependencyIds.Contains(dependencyId))
        {
            return this;
        }

        return this with
        {
            DependencyIds = DependencyIds.Add(dependencyId),
            UpdatedAtUtc = updatedAtUtc,
        };
    }

    public static WorkTask Create(
        string title,
        DateTimeOffset createdAtUtc,
        string? projectSlug = null,
        bool isBillable = true,
        ImmutableList<string>? tags = null)
    {
        return new WorkTask(
            TaskId.New(),
            title,
            null,
            projectSlug,
            tags ?? ImmutableList<string>.Empty,
            ImmutableList<TaskId>.Empty,
            isBillable,
            TaskState.NotStarted,
            createdAtUtc,
            createdAtUtc);
    }
}