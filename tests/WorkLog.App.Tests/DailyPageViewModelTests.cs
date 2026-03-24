using System.Collections.Immutable;
using WorkLog.App.Features.Daily.ViewModels;
using WorkLog.Application.Features.Daily;
using WorkLog.Application.Features.Migration;
using WorkLog.Application.Features.QuickCapture;
using WorkLog.Application.Features.Reporting;
using WorkLog.Application.Features.TimeTracking;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;
using WorkLog.Domain.TimeTracking;

namespace WorkLog.App.Tests;

public sealed class DailyPageViewModelTests
{
    [Fact]
    public async Task LoadAsync_UsesParsedDateAndPopulatesDerivedCounts()
    {
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(
                CreateTask("In progress", TaskState.InProgress),
                CreateTask("Not started", TaskState.NotStarted),
                CreateTask("Blocked", TaskState.Blocked),
                CreateTask("Completed", TaskState.Completed)),
            ImmutableList.Create(
                CreateTimeEntry("Billable entry", true, 90 * 60),
                CreateTimeEntry("Non-billable entry", false, 15 * 60)),
            ImmutableList<WorkSession>.Empty,
            MigrationReviewed: false);

        var migrationService = new StubMigrationService(new MigrationResult(workspace, null, true));
        var dailyWorkspaceService = new StubDailyWorkspaceService(workspace);
        var timerCoordinatorService = new TimerCoordinatorService();
        var reportingService = new StubReportingService();
        var viewModel = new DailyPageViewModel(migrationService, dailyWorkspaceService, new QuickCaptureService(timerCoordinatorService), reportingService, timerCoordinatorService, () => new DateTimeOffset(2026, 3, 22, 12, 0, 0, TimeSpan.Zero));

        await viewModel.LoadAsync("2026-03-22", new DateOnly(2026, 3, 1));

        Assert.Equal(new DayId(new DateOnly(2026, 3, 22)), viewModel.CurrentDayId);
        Assert.Equal(1, viewModel.InProgressCount);
        Assert.Equal(1, viewModel.NotStartedCount);
        Assert.Equal(1, viewModel.BlockedCount);
        Assert.Equal(1, viewModel.CompletedCount);
        Assert.Equal(2, viewModel.LoggedEntryCount);
        Assert.Equal(90, viewModel.BillableMinutes);
        Assert.True(viewModel.CreatedByMigration);
    }

    [Fact]
    public async Task CreateTaskAsync_AddsTaskAndClearsDraftTitle()
    {
        var workspace = DayWorkspace.CreateEmpty(new DayId(new DateOnly(2026, 3, 22)));
        var migrationService = new StubMigrationService(new MigrationResult(workspace, null, false));
        var dailyWorkspaceService = new StubDailyWorkspaceService(workspace);
        var timerCoordinatorService = new TimerCoordinatorService();
        var viewModel = new DailyPageViewModel(migrationService, dailyWorkspaceService, new QuickCaptureService(timerCoordinatorService), new StubReportingService(), timerCoordinatorService);

        await viewModel.LoadAsync("2026-03-22", new DateOnly(2026, 3, 22));
        viewModel.DraftTaskTitle = "Draft stand-up notes";

        await viewModel.CreateTaskAsync();

        Assert.Single(viewModel.NotStartedTasks);
        Assert.Equal(string.Empty, viewModel.DraftTaskTitle);
        Assert.NotNull(dailyWorkspaceService.LastSavedWorkspace);
    }

    [Fact]
    public async Task StartAndStopTaskAsync_TracksActiveTimerAndLoggedEntry()
    {
        var task = WorkTask.Create("API migration audit", DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);

        var currentTime = new DateTimeOffset(2026, 3, 22, 9, 0, 0, TimeSpan.Zero);
        var migrationService = new StubMigrationService(new MigrationResult(workspace, null, false));
        var dailyWorkspaceService = new StubDailyWorkspaceService(workspace);
        var timerCoordinatorService = new TimerCoordinatorService();
        var viewModel = new DailyPageViewModel(migrationService, dailyWorkspaceService, new QuickCaptureService(timerCoordinatorService), new StubReportingService(), timerCoordinatorService, () => currentTime);

        await viewModel.LoadAsync("2026-03-22", new DateOnly(2026, 3, 22));
        await viewModel.StartTaskAsync(task.Id);

        Assert.Equal("API migration audit", viewModel.ActiveTimerTitle);
        Assert.Single(viewModel.InProgressTasks);

        currentTime = currentTime.AddMinutes(12);
        await viewModel.StopTaskAsync(task.Id);

        Assert.Equal(1, viewModel.LoggedEntryCount);
        Assert.Equal(12, viewModel.InProgressTasks[0].LoggedMinutes);
        Assert.Equal(0, viewModel.InProgressTasks[0].ActiveMinutes);
        Assert.Equal(WorkSessionState.Logged, viewModel.InProgressTasks[0].SessionState);
    }

    [Fact]
    public void ResolveDayId_FallsBackToTodayWhenDateIsInvalid()
    {
        var resolvedDayId = DailyPageViewModel.ResolveDayId("not-a-date", new DateOnly(2026, 3, 25));

        Assert.Equal(new DayId(new DateOnly(2026, 3, 25)), resolvedDayId);
    }

    [Fact]
    public async Task ExecuteQuickCaptureAsync_UpdatesTaskMetadataUsingExpandedGrammar()
    {
        var task = WorkTask.Create("Refine reporting", DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false);

        var migrationService = new StubMigrationService(new MigrationResult(workspace, null, false));
        var dailyWorkspaceService = new StubDailyWorkspaceService(workspace);
        var timerCoordinatorService = new TimerCoordinatorService();
        var viewModel = new DailyPageViewModel(migrationService, dailyWorkspaceService, new QuickCaptureService(timerCoordinatorService), new StubReportingService(), timerCoordinatorService);

        await viewModel.LoadAsync("2026-03-22", new DateOnly(2026, 3, 22));
        viewModel.SetQuickCaptureText("project: Refine reporting @worklog");

        await viewModel.SubmitQuickCaptureAsync();

        Assert.Equal("Moved 'Refine reporting' to @worklog.", viewModel.QuickCaptureFeedback);
        Assert.Equal("worklog", Assert.Single(viewModel.NotStartedTasks).ProjectSlug);
    }

    [Fact]
    public async Task ConfirmMigrationReviewAsync_LocksReviewAndStoresStandupPreview()
    {
        var task = WorkTask.Create("API migration audit", DateTimeOffset.UtcNow).Block(DateTimeOffset.UtcNow);
        var workspace = new DayWorkspace(
            new DayId(new DateOnly(2026, 3, 22)),
            ImmutableList.Create(task),
            ImmutableList<TimeEntry>.Empty,
            ImmutableList<WorkSession>.Empty,
            false)
        {
            MigrationItems = ImmutableList.Create(new MigrationReviewItem(task, CarryForwardDecision.KeepBlocked)),
        };

        var viewModel = new DailyPageViewModel(
            new StubMigrationService(new MigrationResult(workspace, null, false)),
            new StubDailyWorkspaceService(workspace),
            new QuickCaptureService(new TimerCoordinatorService()),
            new StubReportingService(),
            new TimerCoordinatorService());

        await viewModel.LoadAsync("2026-03-22", new DateOnly(2026, 3, 22));
        await viewModel.ConfirmMigrationReviewAsync();

        Assert.True(viewModel.MigrationReviewLocked);
        Assert.Contains("blockers remain", viewModel.StandupPreview);
    }

    [Fact]
    public async Task LoadAsync_PopulatesProjectLensCardsFromReportingService()
    {
        var workspace = DayWorkspace.CreateEmpty(new DayId(new DateOnly(2026, 3, 22)));
        var reportingService = new StubReportingService(
            new ReportingResult(
                new DateOnly(2026, 3, 17),
                new DateOnly(2026, 3, 23),
                ReportingRangeKind.Week,
                120,
                90,
                ["platform"],
                [new ReportingProjectSummary("platform", 120, 90, 2, ["backend"])],
                []));

        var viewModel = new DailyPageViewModel(
            new StubMigrationService(new MigrationResult(workspace, null, false)),
            new StubDailyWorkspaceService(workspace),
            new QuickCaptureService(new TimerCoordinatorService()),
            reportingService,
            new TimerCoordinatorService());

        await viewModel.LoadAsync("2026-03-22", new DateOnly(2026, 3, 22));

        var card = Assert.Single(viewModel.ProjectLensCards);
        Assert.Equal("platform", card.ProjectSlug);
        Assert.Equal(120, card.WeekMinutes);
    }

    private static WorkTask CreateTask(string title, TaskState taskState)
    {
        return WorkTask.Create(title, DateTimeOffset.UtcNow) with { State = taskState };
    }

    private static TimeEntry CreateTimeEntry(string title, bool isBillable, long durationSeconds)
    {
        return new TimeEntry(
            TimeEntryId.New(),
            new DayId(new DateOnly(2026, 3, 22)),
            null,
            title,
            durationSeconds,
            isBillable,
            null,
            ImmutableList<string>.Empty,
            null,
            TimeEntryState.Logged,
            DateTimeOffset.UtcNow);
    }

    private sealed class StubMigrationService : IMigrationService
    {
        private readonly MigrationResult migrationResult;

        public StubMigrationService(MigrationResult migrationResult)
        {
            this.migrationResult = migrationResult;
        }

        public ValueTask<MigrationResult> EnsureWorkspaceForDayAsync(DayId targetDayId, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(migrationResult);
        }
    }

    private sealed class StubDailyWorkspaceService : IDailyWorkspaceService
    {
        private DayWorkspace workspace;

        public StubDailyWorkspaceService(DayWorkspace workspace)
        {
            this.workspace = workspace;
        }

        public DayWorkspace? LastSavedWorkspace { get; private set; }

        public ValueTask<DayWorkspace> GetOrCreateAsync(DayId dayId, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(workspace);
        }

        public ValueTask SaveAsync(DayWorkspace workspace, CancellationToken cancellationToken = default)
        {
            this.workspace = workspace;
            LastSavedWorkspace = workspace;

            return ValueTask.CompletedTask;
        }
    }

    private sealed class StubReportingService : IReportingService
    {
        private readonly ReportingResult result;

        public StubReportingService(ReportingResult? result = null)
        {
            this.result = result ?? new ReportingResult(
                new DateOnly(2026, 3, 22),
                new DateOnly(2026, 3, 22),
                ReportingRangeKind.Day,
                0,
                0,
                ImmutableList<string>.Empty,
                ImmutableList<ReportingProjectSummary>.Empty,
                ImmutableList<ReportingBucket>.Empty);
        }

        public ValueTask<ReportingResult> GetReportAsync(ReportingQuery query, CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(result with { RangeKind = query.RangeKind });
        }
    }
}