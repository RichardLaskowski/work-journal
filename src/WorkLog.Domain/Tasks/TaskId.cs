namespace WorkLog.Domain.Tasks;

public readonly record struct TaskId(Guid Value)
{
    public static TaskId New()
    {
        return new TaskId(Guid.NewGuid());
    }

    public override string ToString()
    {
        return Value.ToString("N");
    }
}