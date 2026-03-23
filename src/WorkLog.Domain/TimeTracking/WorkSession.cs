using WorkLog.Domain.Tasks;

namespace WorkLog.Domain.TimeTracking;

public sealed record WorkSession(
    WorkSessionId Id,
    TaskId TaskId,
    WorkSessionState State,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset LastStateChangedAtUtc,
    long AccumulatedSeconds)
{
    public static WorkSession StartNew(TaskId taskId, DateTimeOffset occurredAtUtc)
    {
        return new WorkSession(
            WorkSessionId.New(),
            taskId,
            WorkSessionState.Active,
            occurredAtUtc,
            occurredAtUtc,
            0);
    }
}