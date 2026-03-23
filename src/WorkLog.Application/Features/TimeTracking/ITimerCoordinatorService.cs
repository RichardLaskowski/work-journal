using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;

namespace WorkLog.Application.Features.TimeTracking;

public interface ITimerCoordinatorService
{
    DayWorkspace StartTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc);

    DayWorkspace PauseTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc);

    DayWorkspace ResumeTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc);

    DayWorkspace StopTimer(DayWorkspace workspace, TaskId taskId, DateTimeOffset occurredAtUtc);
}