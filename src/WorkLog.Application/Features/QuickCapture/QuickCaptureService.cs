using System.Collections.Immutable;
using System.Text.RegularExpressions;
using WorkLog.Domain.Days;
using WorkLog.Domain.Tasks;

namespace WorkLog.Application.Features.QuickCapture;

public sealed class QuickCaptureService : IQuickCaptureService
{
    private readonly Features.TimeTracking.ITimerCoordinatorService timerCoordinatorService;

    public QuickCaptureService(Features.TimeTracking.ITimerCoordinatorService timerCoordinatorService)
    {
        this.timerCoordinatorService = timerCoordinatorService;
    }

    public QuickCapturePreview Preview(string input, DayWorkspace? workspace)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return new QuickCapturePreview(false, "Type a command such as task:, start:, done:, block:, stop, or time:.");
        }

        var normalized = input.Trim();

        if (normalized.StartsWith("task:", StringComparison.OrdinalIgnoreCase))
        {
            var command = ParseTaskCommand(normalized[5..]);
            return new QuickCapturePreview(!string.IsNullOrWhiteSpace(command.Title), $"Create task '{command.Title}'{BuildCommandTail(command.ProjectSlug, command.Tags, command.IsBillable)}.");
        }

        if (normalized.StartsWith("start:", StringComparison.OrdinalIgnoreCase))
        {
            return new QuickCapturePreview(true, $"Start timer for '{normalized[6..].Trim()}'.");
        }

        if (normalized.StartsWith("done:", StringComparison.OrdinalIgnoreCase))
        {
            return new QuickCapturePreview(true, $"Mark '{normalized[5..].Trim()}' complete.");
        }

        if (normalized.StartsWith("block:", StringComparison.OrdinalIgnoreCase))
        {
            return new QuickCapturePreview(true, $"Block '{normalized[6..].Trim()}'.");
        }

        if (normalized.StartsWith("time:", StringComparison.OrdinalIgnoreCase))
        {
            return BuildTimePreview(normalized[5..]);
        }

        if (normalized.StartsWith("project:", StringComparison.OrdinalIgnoreCase))
        {
            return BuildMutationPreview(normalized[8..], "Reassign project");
        }

        if (normalized.StartsWith("tags:", StringComparison.OrdinalIgnoreCase))
        {
            return BuildMutationPreview(normalized[5..], "Replace tags");
        }

        if (normalized.StartsWith("depends:", StringComparison.OrdinalIgnoreCase))
        {
            return BuildDependencyPreview(normalized[8..]);
        }

        if (normalized.StartsWith("carry:", StringComparison.OrdinalIgnoreCase))
        {
            return new QuickCapturePreview(true, $"Carry forward '{normalized[6..].Trim()}'.");
        }

        if (normalized.StartsWith("leave:", StringComparison.OrdinalIgnoreCase))
        {
            return new QuickCapturePreview(true, $"Leave behind '{normalized[6..].Trim()}'.");
        }

        if (normalized.StartsWith("restore:", StringComparison.OrdinalIgnoreCase))
        {
            return new QuickCapturePreview(true, $"Restore '{normalized[8..].Trim()}' to today's page.");
        }

        if (normalized.Equals("stop", StringComparison.OrdinalIgnoreCase))
        {
            var hasActiveTimer = workspace?.WorkSessions.Any(session => session.State == Domain.TimeTracking.WorkSessionState.Active) ?? false;
            return new QuickCapturePreview(hasActiveTimer, hasActiveTimer ? "Stop the active timer and log an entry." : "No active timer to stop.");
        }

        return new QuickCapturePreview(false, "Unsupported command. Use task:, start:, done:, block:, stop, or time:.");
    }

    public ValueTask<QuickCaptureExecutionResult> ExecuteAsync(
        DayWorkspace workspace,
        string input,
        DateTimeOffset occurredAtUtc,
        CancellationToken cancellationToken = default)
    {
        var normalized = input.Trim();

        if (normalized.StartsWith("task:", StringComparison.OrdinalIgnoreCase))
        {
            var command = ParseTaskCommand(normalized[5..]);

            if (string.IsNullOrWhiteSpace(command.Title))
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "Task title is required."));
            }

            var updatedWorkspace = DayWorkspaceCommands.CreateTask(
                workspace,
                command.Title,
                occurredAtUtc,
                command.ProjectSlug,
                command.IsBillable,
                command.Tags);

            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"Added '{command.Title}'."));
        }

        if (normalized.StartsWith("start:", StringComparison.OrdinalIgnoreCase))
        {
            var title = normalized[6..].Trim();
            var task = FindTask(workspace, title);

            if (task is null)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, $"Task '{title}' was not found."));
            }

            var updatedWorkspace = timerCoordinatorService.StartTimer(workspace, task.Id, occurredAtUtc);
            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"Started '{task.Title}'."));
        }

        if (normalized.StartsWith("done:", StringComparison.OrdinalIgnoreCase))
        {
            var title = normalized[5..].Trim();
            var task = FindTask(workspace, title);

            if (task is null)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, $"Task '{title}' was not found."));
            }

            var updatedWorkspace = DayWorkspaceCommands.CompleteTask(workspace, task.Id, occurredAtUtc);
            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"Completed '{task.Title}'."));
        }

        if (normalized.StartsWith("block:", StringComparison.OrdinalIgnoreCase))
        {
            var title = normalized[6..].Trim();
            var task = FindTask(workspace, title);

            if (task is null)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, $"Task '{title}' was not found."));
            }

            var updatedWorkspace = DayWorkspaceCommands.BlockTask(workspace, task.Id, occurredAtUtc);
            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"Blocked '{task.Title}'."));
        }

        if (normalized.StartsWith("time:", StringComparison.OrdinalIgnoreCase))
        {
            var parsedTimeCommand = ParseTimeCommand(normalized[5..]);

            if (!parsedTimeCommand.DurationSeconds.HasValue || string.IsNullOrWhiteSpace(parsedTimeCommand.Title))
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "Time commands must provide a duration and title."));
            }

            var matchedTask = FindTask(workspace, parsedTimeCommand.Title);
            var updatedWorkspace = DayWorkspaceCommands.LogTimeEntry(
                workspace,
                parsedTimeCommand.Title,
                parsedTimeCommand.DurationSeconds.Value,
                occurredAtUtc,
                matchedTask?.Id,
                parsedTimeCommand.ProjectSlug ?? matchedTask?.ProjectSlug,
                parsedTimeCommand.IsBillable,
                parsedTimeCommand.Tags);

            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"Logged time for '{parsedTimeCommand.Title}'."));
        }

        if (normalized.StartsWith("project:", StringComparison.OrdinalIgnoreCase))
        {
            var parsed = ParseProjectCommand(normalized[8..]);

            if (string.IsNullOrWhiteSpace(parsed.TaskTitle) || string.IsNullOrWhiteSpace(parsed.ProjectSlug))
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "Project commands must include a task title and @project."));
            }

            var task = FindTask(workspace, parsed.TaskTitle);

            if (task is null)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, $"Task '{parsed.TaskTitle}' was not found."));
            }

            var updatedWorkspace = DayWorkspaceCommands.AssignTaskProject(workspace, task.Id, parsed.ProjectSlug, occurredAtUtc);
            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"Moved '{task.Title}' to @{parsed.ProjectSlug}."));
        }

        if (normalized.StartsWith("tags:", StringComparison.OrdinalIgnoreCase))
        {
            var parsed = ParseTagsCommand(normalized[5..]);

            if (string.IsNullOrWhiteSpace(parsed.TaskTitle) || parsed.Tags.Count == 0)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "Tags commands must include a task title and at least one #tag."));
            }

            var task = FindTask(workspace, parsed.TaskTitle);

            if (task is null)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, $"Task '{parsed.TaskTitle}' was not found."));
            }

            var updatedWorkspace = DayWorkspaceCommands.ReplaceTaskTags(workspace, task.Id, parsed.Tags, occurredAtUtc);
            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"Updated tags for '{task.Title}'."));
        }

        if (normalized.StartsWith("depends:", StringComparison.OrdinalIgnoreCase))
        {
            var parsed = ParseDependencyCommand(normalized[8..]);

            if (string.IsNullOrWhiteSpace(parsed.TaskTitle) || string.IsNullOrWhiteSpace(parsed.DependencyTitle))
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "Dependency commands must use '<task> -> <dependency>'."));
            }

            var task = FindTask(workspace, parsed.TaskTitle);
            var dependency = FindTask(workspace, parsed.DependencyTitle);

            if (task is null || dependency is null)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "Both task and dependency must exist to create a dependency link."));
            }

            var updatedWorkspace = DayWorkspaceCommands.AddTaskDependency(workspace, task.Id, dependency.Id, occurredAtUtc);
            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"'{task.Title}' now depends on '{dependency.Title}'."));
        }

        if (normalized.StartsWith("carry:", StringComparison.OrdinalIgnoreCase))
        {
            return ApplyMigrationDecision(workspace, normalized[6..], CarryForwardDecision.CarryForward, occurredAtUtc, "Carried forward");
        }

        if (normalized.StartsWith("leave:", StringComparison.OrdinalIgnoreCase))
        {
            return ApplyMigrationDecision(workspace, normalized[6..], CarryForwardDecision.LeaveBehind, occurredAtUtc, "Left behind");
        }

        if (normalized.StartsWith("restore:", StringComparison.OrdinalIgnoreCase))
        {
            return ApplyMigrationDecision(workspace, normalized[8..], CarryForwardDecision.CarryForward, occurredAtUtc, "Restored");
        }

        if (normalized.Equals("stop", StringComparison.OrdinalIgnoreCase))
        {
            var activeSession = workspace.WorkSessions.LastOrDefault(session => session.State == Domain.TimeTracking.WorkSessionState.Active);

            if (activeSession is null)
            {
                return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "No active timer to stop."));
            }

            var updatedWorkspace = timerCoordinatorService.StopTimer(workspace, activeSession.TaskId, occurredAtUtc);
            return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, "Stopped active timer."));
        }

        return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, "Unsupported command."));
    }

    private static QuickCapturePreview BuildMutationPreview(string rawInput, string verb)
    {
        return new QuickCapturePreview(!string.IsNullOrWhiteSpace(rawInput.Trim()), $"{verb} using '{rawInput.Trim()}'.");
    }

    private static QuickCapturePreview BuildDependencyPreview(string rawInput)
    {
        var parsed = ParseDependencyCommand(rawInput);
        return new QuickCapturePreview(
            !string.IsNullOrWhiteSpace(parsed.TaskTitle) && !string.IsNullOrWhiteSpace(parsed.DependencyTitle),
            $"Make '{parsed.TaskTitle}' depend on '{parsed.DependencyTitle}'.");
    }

    private static QuickCapturePreview BuildTimePreview(string rawInput)
    {
        var parsed = ParseTimeCommand(rawInput);

        if (!parsed.DurationSeconds.HasValue || string.IsNullOrWhiteSpace(parsed.Title))
        {
            return new QuickCapturePreview(false, "Time commands need a duration like 15m or 1h 20m plus a title.");
        }

        return new QuickCapturePreview(true, $"Log {parsed.DurationSeconds.Value / 60} minutes for '{parsed.Title}'{BuildCommandTail(parsed.ProjectSlug, parsed.Tags, parsed.IsBillable)}.");
    }

    private static WorkTask? FindTask(DayWorkspace workspace, string title)
    {
        return workspace.Tasks.SingleOrDefault(task => string.Equals(task.Title, title, StringComparison.OrdinalIgnoreCase));
    }

    private static ParsedTaskCommand ParseTaskCommand(string rawInput)
    {
        var tokens = Tokenize(rawInput);
        var tags = tokens.Where(token => token.StartsWith('#')).Select(token => token.TrimStart('#')).ToImmutableList();
        var projectSlug = tokens.FirstOrDefault(token => token.StartsWith('@'))?.TrimStart('@');
        var isBillable = !tokens.Any(token => token.Equals("non-billable", StringComparison.OrdinalIgnoreCase) || token.Equals("nb", StringComparison.OrdinalIgnoreCase));
        var title = string.Join(' ', tokens.Where(token => !token.StartsWith('#') && !token.StartsWith('@') && !token.Equals("non-billable", StringComparison.OrdinalIgnoreCase) && !token.Equals("nb", StringComparison.OrdinalIgnoreCase))).Trim();

        return new ParsedTaskCommand(title, projectSlug, tags, isBillable);
    }

    private static ParsedTimeCommand ParseTimeCommand(string rawInput)
    {
        var tokens = Tokenize(rawInput).ToList();
        var durationTokenCount = 0;
        var durationTokens = new List<string>();

        foreach (var token in tokens)
        {
            if (Regex.IsMatch(token, "^\\d+[hm]$", RegexOptions.IgnoreCase))
            {
                durationTokens.Add(token);
                durationTokenCount++;
                continue;
            }

            break;
        }

        var remainingTokens = tokens.Skip(durationTokenCount).ToList();
        var tags = remainingTokens.Where(token => token.StartsWith('#')).Select(token => token.TrimStart('#')).ToImmutableList();
        var projectSlug = remainingTokens.FirstOrDefault(token => token.StartsWith('@'))?.TrimStart('@');
        var isBillable = !remainingTokens.Any(token => token.Equals("non-billable", StringComparison.OrdinalIgnoreCase) || token.Equals("nb", StringComparison.OrdinalIgnoreCase));
        var title = string.Join(' ', remainingTokens.Where(token => !token.StartsWith('#') && !token.StartsWith('@') && !token.Equals("non-billable", StringComparison.OrdinalIgnoreCase) && !token.Equals("nb", StringComparison.OrdinalIgnoreCase))).Trim();

        return new ParsedTimeCommand(ParseDurationSeconds(durationTokens), title, projectSlug, tags, isBillable);
    }

    private static ParsedProjectCommand ParseProjectCommand(string rawInput)
    {
        var tokens = Tokenize(rawInput);
        var projectSlug = tokens.FirstOrDefault(token => token.StartsWith('@'))?.TrimStart('@');
        var taskTitle = string.Join(' ', tokens.Where(token => !token.StartsWith('@'))).Trim();

        return new ParsedProjectCommand(taskTitle, projectSlug);
    }

    private static ParsedTagsCommand ParseTagsCommand(string rawInput)
    {
        var tokens = Tokenize(rawInput);
        var tags = tokens.Where(token => token.StartsWith('#')).Select(token => token.TrimStart('#')).ToImmutableList();
        var taskTitle = string.Join(' ', tokens.Where(token => !token.StartsWith('#'))).Trim();

        return new ParsedTagsCommand(taskTitle, tags);
    }

    private static ParsedDependencyCommand ParseDependencyCommand(string rawInput)
    {
        var parts = rawInput.Split("->", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        return parts.Length == 2
            ? new ParsedDependencyCommand(parts[0].Trim(), parts[1].Trim())
            : new ParsedDependencyCommand(string.Empty, string.Empty);
    }

    private static List<string> Tokenize(string rawInput)
    {
        return rawInput
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }

    private static long? ParseDurationSeconds(IEnumerable<string> tokens)
    {
        long totalSeconds = 0;
        var found = false;

        foreach (var token in tokens)
        {
            var normalized = token.ToLowerInvariant();

            if (normalized.EndsWith('h') && int.TryParse(normalized[..^1], out var hours))
            {
                totalSeconds += hours * 3600L;
                found = true;
            }
            else if (normalized.EndsWith('m') && int.TryParse(normalized[..^1], out var minutes))
            {
                totalSeconds += minutes * 60L;
                found = true;
            }
        }

        return found ? totalSeconds : null;
    }

    private static string BuildCommandTail(string? projectSlug, ImmutableList<string> tags, bool isBillable)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(projectSlug))
        {
            parts.Add($"@{projectSlug}");
        }

        if (tags.Count > 0)
        {
            parts.Add(string.Join(' ', tags.Select(tag => $"#{tag}")));
        }

        parts.Add(isBillable ? "billable" : "non-billable");

        return parts.Count == 0 ? string.Empty : $" ({string.Join(" · ", parts)})";
    }

    private static ValueTask<QuickCaptureExecutionResult> ApplyMigrationDecision(
        DayWorkspace workspace,
        string rawTitle,
        CarryForwardDecision decision,
        DateTimeOffset occurredAtUtc,
        string verb)
    {
        var title = rawTitle.Trim();
        var item = workspace.MigrationItems.SingleOrDefault(candidate => string.Equals(candidate.Task.Title, title, StringComparison.OrdinalIgnoreCase));

        if (item is null)
        {
            return ValueTask.FromResult(new QuickCaptureExecutionResult(false, workspace, $"Migration item '{title}' was not found."));
        }

        var updatedWorkspace = DayWorkspaceCommands.UpdateMigrationDecision(workspace, item.Task.Id, decision, occurredAtUtc);
        return ValueTask.FromResult(new QuickCaptureExecutionResult(true, updatedWorkspace, $"{verb} '{item.Task.Title}'."));
    }

    private sealed record ParsedTaskCommand(string Title, string? ProjectSlug, ImmutableList<string> Tags, bool IsBillable);

    private sealed record ParsedTimeCommand(long? DurationSeconds, string Title, string? ProjectSlug, ImmutableList<string> Tags, bool IsBillable);

    private sealed record ParsedProjectCommand(string TaskTitle, string? ProjectSlug);

    private sealed record ParsedTagsCommand(string TaskTitle, ImmutableList<string> Tags);

    private sealed record ParsedDependencyCommand(string TaskTitle, string DependencyTitle);
}