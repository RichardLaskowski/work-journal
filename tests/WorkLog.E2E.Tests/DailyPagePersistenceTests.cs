using System.Diagnostics;
using System.Net.Http;
using Microsoft.Playwright;

namespace WorkLog.E2E.Tests;

public sealed class DailyPagePersistenceTests : IAsyncLifetime
{
    private const string BaseUrl = "http://127.0.0.1:5099";

    private IBrowser browser = default!;
    private IBrowserContext browserContext = default!;
    private IPage page = default!;
    private IPlaywright playwright = default!;
    private Process? serverProcess;

    [Fact]
    public async Task DailyPage_PersistsTaskAcrossReloadUsingIndexedDb()
    {
        await page.GotoAsync($"{BaseUrl}/day/2026-03-22");
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");

        var taskTitle = "persistent task";

        await page.Locator("[data-testid='quick-capture-input']").FillAsync($"task: {taskTitle} @worklog #ux");
        await page.Locator("[data-testid='quick-capture-commit']").ClickAsync();
        await page.WaitForSelectorAsync($"text={taskTitle}");

        await page.ReloadAsync();
        await page.WaitForSelectorAsync("[data-testid='quick-capture-input']");

        var visibleText = await page.TextContentAsync("body");

        Assert.Contains(taskTitle, visibleText, StringComparison.OrdinalIgnoreCase);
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

        var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start the Blazor app process.");

        return process;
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