namespace WorkLog.Domain.TimeTracking;

public readonly record struct TimeEntryId(Guid Value)
{
    public static TimeEntryId New()
    {
        return new TimeEntryId(Guid.NewGuid());
    }

    public override string ToString()
    {
        return Value.ToString("N");
    }
}