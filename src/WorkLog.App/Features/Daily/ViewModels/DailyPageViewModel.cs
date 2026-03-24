using WorkLog.Application.Features.Daily;
using WorkLog.Application.Features.Migration;
using WorkLog.Application.Features.QuickCapture;
using WorkLog.Application.Features.Reporting;
using WorkLog.Application.Features.TimeTracking;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.App.Features.Daily.ViewModels;

public sealed class DailyPageViewModel
{
    private readonly IDailyWorkspaceService dailyWorkspaceService;
    private readonly IMigrationService migrationService;
    private readonly IQuickCaptureService quickCaptureService;
    private readonly IReportingService reportingService;
    private readonly ITimerCoordinatorService timerCoordinatorService;
    private readonly Func<DateTimeOffset> utcNowFactory;

    public DailyPageViewModel(
        IMigrationService migrationService,
        IDailyWorkspaceService dailyWorkspaceService,
        IQuickCaptureService quickCaptureService,
        IReportingService reportingService,
        ITimerCoordinatorService timerCoordinatorService,
        Func<DateTimeOffset>? utcNowFactory = null)
    {
        this.migrationService = migrationService;
        this.dailyWorkspaceService = dailyWorkspaceService;
        this.quickCaptureService = quickCaptureService;
        this.reportingService = reportingService;
        this.timerCoordinatorService = timerCoordinatorService;
        this.utcNowFactory = utcNowFactory ?? (() => DateTimeOffset.UtcNow);
    }

    public DayWorkspace? Workspace { get; private set; }

    public DayId CurrentDayId { get; private set; }

    public bool CreatedByMigration { get; private set; }

    public string DraftTaskTitle { get; set; } = string.Empty;

    public string QuickCaptureText { get; private set; } = string.Empty;

    public string QuickCapturePreview { get; private set; } = "Type a command such as task:, start:, done:, block:, stop, or time:.";

    public string QuickCaptureFeedback { get; private set; } = "Ready.";

    public IReadOnlyList<ProjectLensCardViewModel> ProjectLensCards { get; private set; } = [];

    public string Title => Workspace is null ? "Work Log" : Workspace.DayId.Value.ToString("dddd, MMMM d");

    public int InProgressCount => CountTasks(TaskState.InProgress);

    public int NotStartedCount => CountTasks(TaskState.NotStarted);

    public int BlockedCount => CountTasks(TaskState.Blocked);

    public int CompletedCount => CountTasks(TaskState.Completed);

    public int LoggedEntryCount => Workspace?.TimeEntries.Count ?? 0;

    public long BillableMinutes => (Workspace?.TimeEntries ?? []).Where(entry => entry.IsBillable).Sum(entry => entry.DurationSeconds / 60);

    public string ActiveTimerTitle => ActiveTaskRow?.Title ?? "No timer running";

    public string ActiveTimerSummary => ActiveTaskRow is null
        ? "Start a task to begin tracking time."
        : $"{ActiveTaskRow.ProjectSlug ?? "no project"} · {ActiveTaskRow.ActiveMinutes} active minutes";

    public IReadOnlyList<DailyTaskRowViewModel> InProgressTasks => GetTasks(TaskState.InProgress);

    public IReadOnlyList<DailyTaskRowViewModel> NotStartedTasks => GetTasks(TaskState.NotStarted);

    public IReadOnlyList<DailyTaskRowViewModel> BlockedTasks => GetTasks(TaskState.Blocked);

    public IReadOnlyList<DailyTaskRowViewModel> CompletedTasks => GetTasks(TaskState.Completed);

    public IReadOnlyList<MigrationReviewRowViewModel> MigrationItems => Workspace?.MigrationItems
        .OrderBy(item => item.Task.Title)
        .Select(item => new MigrationReviewRowViewModel(
            item.Task.Id,
            item.Task.Title,
            BuildMigrationMeta(item),
            item.Task.State,
            item.Decision))
        .ToList() ?? [];

    public bool HasMigrationItems => MigrationItems.Count > 0;

    public bool MigrationReviewLocked => Workspace?.MigrationReviewed ?? false;

    public string CarriedSummary => BuildDecisionSummary(CarryForwardDecision.CarryForward);

    public string LeftBehindSummary => BuildDecisionSummary(CarryForwardDecision.LeaveBehind);

    public string BlockedArrivalSummary => BuildDecisionSummary(CarryForwardDecision.KeepBlocked);

    public string StandupPreview => Workspace?.StandupPreview ?? BuildStandupPreview();

    private DailyTaskRowViewModel? ActiveTaskRow => GetAllTasks().SingleOrDefault(task => task.SessionState == WorkSessionState.Active);

    public async ValueTask LoadAsync(string? dateText, DateOnly today, CancellationToken cancellationToken = default)
    {
        CurrentDayId = ResolveDayId(dateText, today);

        var migrationResult = await migrationService.EnsureWorkspaceForDayAsync(
            CurrentDayId,
            utcNowFactory(),
            cancellationToken);

        Workspace = migrationResult.Workspace;
        CreatedByMigration = migrationResult.CreatedNewWorkspace;
        RefreshQuickCapturePreview();
        await RefreshProjectLensAsync(cancellationToken);
    }

    public async ValueTask CreateTaskAsync(CancellationToken cancellationToken = default)
    {
        if (Workspace is null || string.IsNullOrWhiteSpace(DraftTaskTitle))
        {
            return;
        }

        Workspace = DayWorkspaceCommands.CreateTask(Workspace, DraftTaskTitle.Trim(), utcNowFactory(), "worklog");
        DraftTaskTitle = string.Empty;

        await PersistWorkspaceAsync(cancellationToken);
    }

    public void SetQuickCaptureText(string value)
    {
        QuickCaptureText = value;
        RefreshQuickCapturePreview();
    }

    public async ValueTask SubmitQuickCaptureAsync(CancellationToken cancellationToken = default)
    {
        if (Workspace is null)
        {
            return;
        }

        var result = await quickCaptureService.ExecuteAsync(Workspace, QuickCaptureText, utcNowFactory(), cancellationToken);

        Workspace = result.Workspace;
        QuickCaptureFeedback = result.Message;

        if (result.Succeeded)
        {
            QuickCaptureText = string.Empty;
        }

        RefreshQuickCapturePreview();

        if (result.Succeeded)
        {
            await PersistWorkspaceAsync(cancellationToken);
        }
    }

    public ValueTask StartTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        return ApplyTimerMutationAsync(taskId, timerCoordinatorService.StartTimer, cancellationToken);
    }

    public ValueTask PauseTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        return ApplyTimerMutationAsync(taskId, timerCoordinatorService.PauseTimer, cancellationToken);
    }

    public ValueTask ResumeTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        return ApplyTimerMutationAsync(taskId, timerCoordinatorService.ResumeTimer, cancellationToken);
    }

    public ValueTask StopTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        return ApplyTimerMutationAsync(taskId, timerCoordinatorService.StopTimer, cancellationToken);
    }

    public async ValueTask CompleteTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        if (Workspace is null)
        {
            return;
        }

        Workspace = DayWorkspaceCommands.CompleteTask(Workspace, taskId, utcNowFactory());
        await PersistWorkspaceAsync(cancellationToken);
    }

    public async ValueTask BlockTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        if (Workspace is null)
        {
            return;
        }

        Workspace = DayWorkspaceCommands.BlockTask(Workspace, taskId, utcNowFactory());
        await PersistWorkspaceAsync(cancellationToken);
    }

    public async ValueTask CarryMigrationTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        await ApplyMigrationDecisionAsync(taskId, CarryForwardDecision.CarryForward, cancellationToken);
    }

    public async ValueTask KeepBlockedMigrationTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        await ApplyMigrationDecisionAsync(taskId, CarryForwardDecision.KeepBlocked, cancellationToken);
    }

    public async ValueTask LeaveMigrationTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        await ApplyMigrationDecisionAsync(taskId, CarryForwardDecision.LeaveBehind, cancellationToken);
    }

    public async ValueTask RestoreMigrationTaskAsync(TaskId taskId, CancellationToken cancellationToken = default)
    {
        await ApplyMigrationDecisionAsync(taskId, CarryForwardDecision.CarryForward, cancellationToken);
    }

    public async ValueTask RegenerateStandupPreviewAsync(CancellationToken cancellationToken = default)
    {
        if (Workspace is null)
        {
            return;
        }

        Workspace = DayWorkspaceCommands.SetStandupPreview(Workspace, BuildStandupPreview());
        await PersistWorkspaceAsync(cancellationToken);
    }

    public async ValueTask ConfirmMigrationReviewAsync(CancellationToken cancellationToken = default)
    {
        if (Workspace is null)
        {
            return;
        }

        Workspace = DayWorkspaceCommands.ConfirmMigrationReview(Workspace, BuildStandupPreview());
        await PersistWorkspaceAsync(cancellationToken);
    }

    public static DayId ResolveDayId(string? dateText, DateOnly today)
    {
        if (DateOnly.TryParse(dateText, out var parsedDate))
        {
            return new DayId(parsedDate);
        }

        return new DayId(today);
    }

    private IReadOnlyList<DailyTaskRowViewModel> GetTasks(TaskState taskState)
    {
        return GetAllTasks().Where(task => task.TaskState == taskState).ToList();
    }

    private IReadOnlyList<DailyTaskRowViewModel> GetAllTasks()
    {
        if (Workspace is null)
        {
            return [];
        }

        return Workspace.Tasks
            .Select(task =>
            {
                var session = Workspace.WorkSessions.LastOrDefault(candidate => candidate.TaskId == task.Id);
                var loggedMinutes = Workspace.TimeEntries
                    .Where(entry => entry.TaskId == task.Id)
                    .Sum(entry => entry.DurationSeconds / 60);

                var activeMinutes = session is null || session.State == WorkSessionState.Logged
                    ? 0
                    : session.AccumulatedSeconds / 60 + (session.State == WorkSessionState.Active ? (long)(utcNowFactory() - session.LastStateChangedAtUtc).TotalMinutes : 0);

                return new DailyTaskRowViewModel(
                    task.Id,
                    task.Title,
                    task.ProjectSlug,
                    task.IsBillable,
                    task.State,
                    session?.State,
                    loggedMinutes,
                    activeMinutes);
            })
            .OrderBy(task => task.Title)
            .ToList();
    }

    private async ValueTask ApplyTimerMutationAsync(
        TaskId taskId,
        Func<DayWorkspace, TaskId, DateTimeOffset, DayWorkspace> mutation,
        CancellationToken cancellationToken)
    {
        if (Workspace is null)
        {
            return;
        }

        Workspace = mutation(Workspace, taskId, utcNowFactory());
        await PersistWorkspaceAsync(cancellationToken);
    }

    private void RefreshQuickCapturePreview()
    {
        QuickCapturePreview = quickCaptureService.Preview(QuickCaptureText, Workspace).Summary;
    }

    private int CountTasks(TaskState taskState)
    {
        return Workspace?.Tasks.Count(task => task.State == taskState) ?? 0;
    }

    private async ValueTask ApplyMigrationDecisionAsync(TaskId taskId, CarryForwardDecision decision, CancellationToken cancellationToken)
    {
        if (Workspace is null || MigrationReviewLocked)
        {
            return;
        }

        Workspace = DayWorkspaceCommands.UpdateMigrationDecision(Workspace, taskId, decision, utcNowFactory());
        await PersistWorkspaceAsync(cancellationToken);
    }

    private async ValueTask PersistWorkspaceAsync(CancellationToken cancellationToken)
    {
        if (Workspace is null)
        {
            return;
        }

        await dailyWorkspaceService.SaveAsync(Workspace, cancellationToken);
        await RefreshProjectLensAsync(cancellationToken);
    }

    private async ValueTask RefreshProjectLensAsync(CancellationToken cancellationToken)
    {
        if (Workspace is null)
        {
            ProjectLensCards = [];
            return;
        }

        var report = await reportingService.GetReportAsync(new ReportingQuery(Workspace.DayId.Value, ReportingRangeKind.Week, null, false), cancellationToken);
        var todayMinutesByProject = Workspace.TimeEntries
            .GroupBy(entry => string.IsNullOrWhiteSpace(entry.ProjectSlug) ? "unassigned" : entry.ProjectSlug!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Sum(entry => entry.DurationSeconds / 60), StringComparer.OrdinalIgnoreCase);

        ProjectLensCards = report.ProjectSummaries
            .Select(summary => new ProjectLensCardViewModel(
                summary.ProjectSlug,
                todayMinutesByProject.TryGetValue(summary.ProjectSlug, out var todayMinutes) ? todayMinutes : 0,
                summary.TotalMinutes,
                BuildProjectTaskSummary(summary.ProjectSlug),
                summary.TopTags.Count == 0 ? "No tags captured yet." : string.Join(' ', summary.TopTags.Select(tag => $"#{tag}")),
                summary.BillableMinutes,
                summary.TotalMinutes - summary.BillableMinutes))
            .ToList();
    }

    private string BuildProjectTaskSummary(string projectSlug)
    {
        if (Workspace is null)
        {
            return "No tasks yet.";
        }

        var titles = Workspace.Tasks
            .Where(task => string.Equals(task.ProjectSlug ?? "unassigned", projectSlug, StringComparison.OrdinalIgnoreCase))
            .Select(task => task.Title)
            .Take(3)
            .ToList();

        return titles.Count == 0 ? "No task titles on today’s page." : string.Join(", ", titles);
    }

    private string BuildMigrationMeta(MigrationReviewItem item)
    {
        var projectText = string.IsNullOrWhiteSpace(item.Task.ProjectSlug) ? "No project" : $"@{item.Task.ProjectSlug}";
        var stateText = item.Task.State switch
        {
            TaskState.InProgress => "In progress yesterday",
            TaskState.Blocked => "Blocked yesterday",
            TaskState.NotStarted => "Queued yesterday",
            _ => item.Task.State.ToString(),
        };

        return $"{projectText} · {stateText}";
    }

    private string BuildDecisionSummary(CarryForwardDecision decision)
    {
        var titles = Workspace?.MigrationItems.Where(item => item.Decision == decision).Select(item => item.Task.Title).ToList() ?? [];
        return titles.Count == 0 ? "None." : string.Join(", ", titles);
    }

    private string BuildStandupPreview()
    {
        if (Workspace is null)
        {
            return "No migration review yet.";
        }

        var completed = Workspace.Tasks.Where(task => task.State == TaskState.Completed).Select(task => task.Title).ToList();
        var blocked = Workspace.MigrationItems.Where(item => item.Decision == CarryForwardDecision.KeepBlocked).Select(item => item.Task.Title).ToList();
        var today = Workspace.MigrationItems.Where(item => item.Decision != CarryForwardDecision.LeaveBehind).Select(item => item.Task.Title).Take(3).ToList();

        var yesterdayText = completed.Count == 0 ? "Yesterday I kept momentum on ongoing work" : $"Yesterday I completed {string.Join(", ", completed)}";
        var blockerText = blocked.Count == 0 ? "there are no active blockers" : $"blockers remain on {string.Join(", ", blocked)}";
        var todayText = today.Count == 0 ? "Today I will shape the next set of tasks." : $"Today I will focus on {string.Join(", ", today)}.";

        return $"{yesterdayText}, {blockerText}, and {todayText}";
    }
}