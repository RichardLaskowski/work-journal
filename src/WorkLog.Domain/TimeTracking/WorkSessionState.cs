namespace WorkLog.Domain.TimeTracking;

public enum WorkSessionState
{
    Active = 0,
    Paused = 1,
    Logged = 2,
    Confirmed = 3,
    Archived = 4,
}