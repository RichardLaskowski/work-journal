using WorkLog.Domain.Days;

namespace WorkLog.Application.Features.QuickCapture;

public sealed record QuickCaptureExecutionResult(bool Succeeded, DayWorkspace Workspace, string Message);