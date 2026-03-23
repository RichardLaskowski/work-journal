namespace WorkLog.Domain.TimeTracking;

public enum TimeEntryState
{
    Draft = 0,
    Active = 1,
    Paused = 2,
    Logged = 3,
    Confirmed = 4,
    Migrated = 5,
    Archived = 6,
}