namespace WorkLog.App.Features.Daily.ViewModels;

public sealed record ProjectLensCardViewModel(
    string ProjectSlug,
    long TodayMinutes,
    long WeekMinutes,
    string TaskSummary,
    string TagSummary,
    long BillableMinutes,
    long NonBillableMinutes);