using System.Diagnostics;
using System.Net.Http;
using Microsoft.Playwright;

namespace WorkLog.E2E.Tests;

public sealed class WorkflowBrowserTests : IAsyncLifetime
{
    private const string BaseUrl = "http://127.0.0.1:5099";

    private IBrowser browser = default!;
    private IBrowserContext browserContext = default!;
    private IPage page = default!;
    private IPlaywright playwright = default!;
    private Process? serverProcess;

    [Fact]
    public async Task MigrationReview_PersistsDecisionAndLockAcrossReload()
    {
        await page.GotoAsync($"{BaseUrl}/day/2026-03-21");
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");

        await CommitQuickCaptureAsync("task: API migration audit @platform #backend");
        await CommitQuickCaptureAsync("task: Export CSV confirmation @platform #ops");
        await CommitQuickCaptureAsync("block: Export CSV confirmation");

        await page.GotoAsync($"{BaseUrl}/day/2026-03-22");
        await page.WaitForSelectorAsync("[data-testid='migration-section']");

        var apiMigrationRow = page.Locator("[data-testid='migration-row']").Filter(new LocatorFilterOptions { HasText = "API migration audit" });
        await apiMigrationRow.GetByTestId("migration-leave").ClickAsync();

        await page.WaitForSelectorAsync("text=Left behind");
        await page.GetByTestId("migration-confirm").ClickAsync();
        await page.WaitForSelectorAsync("[data-testid='migration-locked']");

        await page.ReloadAsync();
        await page.WaitForSelectorAsync("[data-testid='migration-section']");

        var visibleText = await page.TextContentAsync("body");

        Assert.Contains("Review locked", visibleText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("API migration audit", visibleText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Left behind", visibleText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MigrationReview_StagesTheWorkflowAndRevealsStandupAfterConfirm()
    {
        await page.GotoAsync($"{BaseUrl}/day/2026-03-21");
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");

        await CommitQuickCaptureAsync("task: Progressive migration audit @platform #backend");
        await CommitQuickCaptureAsync("task: Review release notes @platform #ops");

        await page.GotoAsync($"{BaseUrl}/day/2026-03-22");
        await page.WaitForSelectorAsync("[data-testid='migration-section']");

        Assert.Equal(
            "Step 2 of 4",
            (await page.GetByTestId("migration-stage-label").TextContentAsync())?.Trim());

        Assert.Equal(0, await page.GetByTestId("standup-surface").CountAsync());

        await page.GetByTestId("migration-confirm").ClickAsync();
        await page.WaitForSelectorAsync("[data-testid='migration-locked']");

        Assert.Equal(
            "Step 4 of 4",
            (await page.GetByTestId("migration-stage-label").TextContentAsync())?.Trim());

        Assert.Equal(1, await page.GetByTestId("standup-surface").CountAsync());
        Assert.Contains("Today I will focus on", await page.GetByTestId("standup-preview").TextContentAsync() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReportingPage_UpdatesTotalsAndEntriesFromSelectors()
    {
        await SeedTimeEntryAsync("2026-03-21", "time: 1h api audit @platform #backend");
        await SeedTimeEntryAsync("2026-03-22", "time: 30m stand-up prep @worklog #writing nb");
        await SeedTimeEntryAsync("2026-03-22", "time: 45m csv review @platform #ops");

        await page.GotoAsync($"{BaseUrl}/reports");
        await page.WaitForSelectorAsync("[data-testid='report-total']");

        await page.GetByTestId("report-date").FillAsync("2026-03-22");
        await page.GetByTestId("report-range-week").ClickAsync();
        await page.WaitForSelectorAsync("text=2h 15m");

        Assert.Equal("2h 15m", (await page.GetByTestId("report-total").TextContentAsync())?.Trim());
        Assert.Equal("1h 45m", (await page.GetByTestId("report-billable").TextContentAsync())?.Trim());

        await page.GetByTestId("report-billable-checkbox").CheckAsync();
        await page.WaitForSelectorAsync("text=1h 45m");
        Assert.DoesNotContain("stand-up prep", await page.TextContentAsync("body"), StringComparison.OrdinalIgnoreCase);

        await page.GetByTestId("report-billable-checkbox").UncheckAsync();
        await page.GetByTestId("report-project").SelectOptionAsync(new[] { "worklog" });
        await page.WaitForSelectorAsync("text=30m");

        var filteredText = await page.TextContentAsync("body");
        Assert.Contains("stand-up prep", filteredText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("csv review", filteredText, StringComparison.OrdinalIgnoreCase);

        await page.GetByTestId("report-range-month").ClickAsync();
        await page.WaitForSelectorAsync("text=Week of");
    }

    [Fact]
    public async Task ProjectPage_ShowsProjectFilteredTotalsAndEntries()
    {
        await SeedTimeEntryAsync("2026-03-21", "time: 1h api audit @platform #backend");
        await SeedTimeEntryAsync("2026-03-22", "time: 45m csv review @platform #ops");
        await SeedTimeEntryAsync("2026-03-22", "time: 30m stand-up prep @worklog #writing nb");

        await page.GotoAsync($"{BaseUrl}/projects/platform");
        await page.WaitForSelectorAsync("[data-testid='project-total']");

        await page.GetByTestId("project-date").FillAsync("2026-03-22");
        await page.GetByTestId("project-range-week").ClickAsync();
        await page.WaitForSelectorAsync("text=1h 45m");

        Assert.Equal("1h 45m", (await page.GetByTestId("project-total").TextContentAsync())?.Trim());
        Assert.Equal("1h 45m", (await page.GetByTestId("project-billable").TextContentAsync())?.Trim());

        var weekText = await page.TextContentAsync("body");
        Assert.Contains("api audit", weekText, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("csv review", weekText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("stand-up prep", weekText, StringComparison.OrdinalIgnoreCase);

        await page.GetByTestId("project-range-day").ClickAsync();
        await page.WaitForSelectorAsync("text=45m");

        Assert.Equal("45m", (await page.GetByTestId("project-total").TextContentAsync())?.Trim());

        await page.GetByTestId("project-range-month").ClickAsync();
        await page.WaitForSelectorAsync("text=Week of");
    }

    [Fact]
    public async Task DailyNavigation_UsesRelativeLabelsNearTodayAndDatesForOlderHistory()
    {
        await page.GotoAsync(BaseUrl);
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");

        Assert.Equal(
            ["YESTERDAY", "TODAY", "TOMORROW"],
            await GetNavButtonTextsAsync());

        await page.GotoAsync($"{BaseUrl}/day/2026-03-22");
        await page.WaitForSelectorAsync(".paper-date-nav button");

        Assert.Equal(
            ["SAT, MAR 21", "YESTERDAY", "TODAY"],
            await GetNavButtonTextsAsync());

        await page.GotoAsync($"{BaseUrl}/day/2026-03-21");
        await page.WaitForSelectorAsync(".paper-date-nav button");

        Assert.Equal(
            ["FRI, MAR 20", "SAT, MAR 21", "SUN, MAR 22"],
            await GetNavButtonTextsAsync());
    }

    [Fact]
    public async Task KeyboardShortcuts_MoveFocusAndNavigateAcrossDailyReportingAndProjectPages()
    {
        await SeedTimeEntryAsync("2026-03-23", "time: 45m csv review @platform #ops");

        await page.GotoAsync(BaseUrl);
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");

        await page.Keyboard.PressAsync("c");
        Assert.Equal(
            "worklog-quick-capture-input",
            await page.EvaluateAsync<string>("document.activeElement?.id ?? ''"));

        await page.Keyboard.PressAsync("Escape");
        await page.Keyboard.PressAsync("m");
        Assert.Equal(
            "worklog-section-migration",
            await page.EvaluateAsync<string>("document.activeElement?.id ?? ''"));

        await page.Keyboard.PressAsync("r");
        await page.WaitForURLAsync("**/reports");

        await page.Keyboard.PressAsync("b");
        await page.WaitForTimeoutAsync(150);
        Assert.Contains("Billable only.", await page.TextContentAsync("body"), StringComparison.OrdinalIgnoreCase);

        await page.Keyboard.PressAsync("p");
        await page.WaitForTimeoutAsync(150);
        Assert.Contains("@platform", await page.TextContentAsync("body"), StringComparison.OrdinalIgnoreCase);

        await page.Keyboard.PressAsync("d");
        await page.WaitForURLAsync("**/");

        await page.GotoAsync($"{BaseUrl}/projects/platform");
        await page.WaitForSelectorAsync("[data-testid='project-total']");

        await page.Keyboard.PressAsync("2");
        await page.WaitForTimeoutAsync(150);
        Assert.Contains("Mar 23 to Mar 29", await page.TextContentAsync("body"), StringComparison.OrdinalIgnoreCase);

        await page.Keyboard.PressAsync("d");
        await page.WaitForURLAsync("**/");
    }

    [Fact]
    public async Task ActiveTimer_ReadoutAdvancesInRealTime()
    {
        await page.GotoAsync($"{BaseUrl}/day/2026-03-23");
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");

        await CommitQuickCaptureAsync("task: Live timer verification @platform #ops");
        await page.GetByRole(AriaRole.Button, new() { Name = "Start" }).First.ClickAsync();

        await page.WaitForSelectorAsync("text=Active");

        var initialReadout = (await page.Locator("[data-testid='active-timer'] .timer-band__readout").TextContentAsync())?.Trim();
        await page.WaitForTimeoutAsync(2100);
        var updatedReadout = (await page.Locator("[data-testid='active-timer'] .timer-band__readout").TextContentAsync())?.Trim();

        Assert.NotEqual(initialReadout, updatedReadout);
        Assert.Matches(@"^(?:\d{2}:)?\d{2}:\d{2}$", updatedReadout ?? string.Empty);
    }

    public async Task InitializeAsync()
    {
        serverProcess = StartServer();
        await WaitForServerAsync();

        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        browserContext = await browser.NewContextAsync();
        page = await browserContext.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        if (page is not null)
        {
            await page.CloseAsync();
        }

        if (browserContext is not null)
        {
            await browserContext.DisposeAsync();
        }

        if (browser is not null)
        {
            await browser.DisposeAsync();
        }

        playwright?.Dispose();

        if (serverProcess is not null && !serverProcess.HasExited)
        {
            serverProcess.Kill(entireProcessTree: true);
            await serverProcess.WaitForExitAsync();
        }
    }

    private async Task SeedTimeEntryAsync(string day, string command)
    {
        await page.GotoAsync($"{BaseUrl}/day/{day}");
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");
        await CommitQuickCaptureAsync(command);
    }

    private async Task CommitQuickCaptureAsync(string command)
    {
        await page.GetByTestId("quick-capture-input").FillAsync(command);
        await page.GetByTestId("quick-capture-commit").ClickAsync();
        await page.WaitForTimeoutAsync(150);
    }

    private async Task<IReadOnlyList<string>> GetNavButtonTextsAsync()
    {
        return (await page.Locator(".paper-date-nav button").AllInnerTextsAsync())
            .Select(text => text.Trim().ToUpperInvariant())
            .ToArray();
    }

    private static Process StartServer()
    {
        var repositoryRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project src{Path.DirectorySeparatorChar}WorkLog.App --urls {BaseUrl}",
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        return Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start the Blazor app process.");
    }

    private static async Task WaitForServerAsync()
    {
        using var httpClient = new HttpClient();

        for (var attempt = 0; attempt < 60; attempt++)
        {
            try
            {
                using var response = await httpClient.GetAsync(BaseUrl);

                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(500);
        }

        throw new TimeoutException("The Blazor app did not start in time for the browser test.");
    }
}