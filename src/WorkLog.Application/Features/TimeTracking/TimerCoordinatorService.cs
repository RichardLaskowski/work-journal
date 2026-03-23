using System.Collections.Immutable;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.Application.Features.TimeTracking;

public sealed class TimerCoordinatorService : ITimerCoordinatorService
{
    public DayWorkspace StartTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc)
    {
        var task = workspace.Tasks.SingleOrDefault(candidate => candidate.Id == taskId)
            ?? throw new InvalidOperationException($"Task '{taskId}' was not found.");

        var updatedTasks = ReplaceTask(workspace.Tasks, task.Start(occurredAtUtc));
        var pausedSessions = PauseActiveSessions(workspace.WorkSessions, occurredAtUtc);
        var existingSession = pausedSessions.SingleOrDefault(candidate => candidate.TaskId == taskId && candidate.State == WorkSessionState.Paused);

        ImmutableList<WorkSession> updatedSessions;

        if (existingSession is null)
        {
            updatedSessions = pausedSessions.Add(WorkSession.StartNew(taskId, occurredAtUtc));
        }
        else
        {
            var resumedSession = existingSession with
            {
                State = WorkSessionState.Active,
                LastStateChangedAtUtc = occurredAtUtc,
            };

            updatedSessions = ReplaceSession(pausedSessions, resumedSession);
        }

        return workspace with
        {
            Tasks = updatedTasks,
            WorkSessions = updatedSessions,
        };
    }

    public DayWorkspace PauseTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc)
    {
        var activeSession = workspace.WorkSessions.SingleOrDefault(candidate => candidate.TaskId == taskId && candidate.State == WorkSessionState.Active)
            ?? throw new InvalidOperationException($"Active work session for task '{taskId}' was not found.");

        var pausedSession = activeSession with
        {
            State = WorkSessionState.Paused,
            LastStateChangedAtUtc = occurredAtUtc,
            AccumulatedSeconds = activeSession.AccumulatedSeconds + GetElapsedSeconds(activeSession.LastStateChangedAtUtc, occurredAtUtc),
        };

        return workspace with
        {
            WorkSessions = ReplaceSession(workspace.WorkSessions, pausedSession),
        };
    }

    public DayWorkspace ResumeTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc)
    {
        var pausedSession = workspace.WorkSessions.SingleOrDefault(candidate => candidate.TaskId == taskId && candidate.State == WorkSessionState.Paused)
            ?? throw new InvalidOperationException($"Paused work session for task '{taskId}' was not found.");

        var pausedActiveSessions = PauseActiveSessions(workspace.WorkSessions, occurredAtUtc);
        var resumedSession = pausedSession with
        {
            State = WorkSessionState.Active,
            LastStateChangedAtUtc = occurredAtUtc,
        };

        return workspace with
        {
            WorkSessions = ReplaceSession(pausedActiveSessions, resumedSession),
        };
    }

    public DayWorkspace StopTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc)
    {
        var task = workspace.Tasks.SingleOrDefault(candidate => candidate.Id == taskId)
            ?? throw new InvalidOperationException($"Task '{taskId}' was not found.");

        var session = workspace.WorkSessions.SingleOrDefault(candidate => candidate.TaskId == taskId && candidate.State is WorkSessionState.Active or WorkSessionState.Paused)
            ?? throw new InvalidOperationException($"Active or paused work session for task '{taskId}' was not found.");

        var durationSeconds = session.AccumulatedSeconds;

        if (session.State == WorkSessionState.Active)
        {
            durationSeconds += GetElapsedSeconds(session.LastStateChangedAtUtc, occurredAtUtc);
        }

        var loggedSession = session with
        {
            State = WorkSessionState.Logged,
            LastStateChangedAtUtc = occurredAtUtc,
            AccumulatedSeconds = durationSeconds,
        };

        var timeEntry = new TimeEntry(
            TimeEntryId.New(),
            workspace.DayId,
            task.Id,
            task.Title,
            durationSeconds,
            task.IsBillable,
            task.ProjectSlug,
            task.Tags,
            task.Note,
            TimeEntryState.Logged,
            occurredAtUtc);

        return workspace with
        {
            WorkSessions = ReplaceSession(workspace.WorkSessions, loggedSession),
            TimeEntries = workspace.TimeEntries.Add(timeEntry),
        };
    }

    private static ImmutableList<WorkSession> PauseActiveSessions(ImmutableList<WorkSession> sessions, DateTimeOffset occurredAtUtc)
    {
        var updatedSessions = sessions;

        foreach (var session in sessions.Where(candidate => candidate.State == WorkSessionState.Active))
        {
            var pausedSession = session with
            {
                State = WorkSessionState.Paused,
                LastStateChangedAtUtc = occurredAtUtc,
                AccumulatedSeconds = session.AccumulatedSeconds + GetElapsedSeconds(session.LastStateChangedAtUtc, occurredAtUtc),
            };

            updatedSessions = ReplaceSession(updatedSessions, pausedSession);
        }

        return updatedSessions;
    }

    private static ImmutableList<WorkTask> ReplaceTask(ImmutableList<WorkTask> tasks, WorkTask task)
    {
        var index = tasks.FindIndex(candidate => candidate.Id == task.Id);

        if (index < 0)
        {
            return tasks.Add(task);
        }

        return tasks.SetItem(index, task);
    }

    private static ImmutableList<WorkSession> ReplaceSession(ImmutableList<WorkSession> sessions, WorkSession session)
    {
        var index = sessions.FindIndex(candidate => candidate.Id == session.Id);

        if (index < 0)
        {
            return sessions.Add(session);
        }

        return sessions.SetItem(index, session);
    }

    private static long GetElapsedSeconds(DateTimeOffset fromUtc, DateTimeOffset toUtc)
    {
        return Math.Max(0, Convert.ToInt64((toUtc - fromUtc).TotalSeconds));
    }
}