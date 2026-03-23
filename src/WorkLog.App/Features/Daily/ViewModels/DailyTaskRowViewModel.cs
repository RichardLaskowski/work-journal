using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.App.Features.Daily.ViewModels;

public sealed record DailyTaskRowViewModel(
    TaskId Id,
    string Title,
    string? ProjectSlug,
    bool IsBillable,
    TaskState TaskState,
    WorkSessionState? SessionState,
    long LoggedMinutes,
    long ActiveMinutes);