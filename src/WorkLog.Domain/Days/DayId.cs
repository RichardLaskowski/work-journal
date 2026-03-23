namespace WorkLog.Domain.Days;

public readonly record struct DayId(DateOnly Value)
{
    public DayId NextDay()
    {
        return new DayId(Value.AddDays(1));
    }

    public DayId PreviousDay()
    {
        return new DayId(Value.AddDays(-1));
    }

    public override string ToString()
    {
        return Value.ToString("yyyy-MM-dd");
    }
}