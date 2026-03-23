namespace WorkLog.Domain.Tasks;

public enum TaskState
{
    NotStarted = 0,
    InProgress = 1,
    Blocked = 2,
    Completed = 3,
    Migrated = 4,
    Archived = 5,
}