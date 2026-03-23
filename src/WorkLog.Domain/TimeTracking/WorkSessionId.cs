namespace WorkLog.Domain.TimeTracking;

public readonly record struct WorkSessionId(Guid Value)
{
    public static WorkSessionId New()
    {
        return new WorkSessionId(Guid.NewGuid());
    }

    public override string ToString()
    {
        return Value.ToString("N");
    }
}