using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;

namespace WorkLog.App.Features.Daily.ViewModels;

public sealed record MigrationReviewRowViewModel(
    TaskId TaskId,
    string Title,
    string Meta,
    TaskState TaskState,
    CarryForwardDecision Decision);