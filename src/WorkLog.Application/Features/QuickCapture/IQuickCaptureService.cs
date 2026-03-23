using WorkLog.Domain.Days;

namespace WorkLog.Application.Features.QuickCapture;

public interface IQuickCaptureService
{
    QuickCapturePreview Preview(string input, DayWorkspace? workspace);

    ValueTask<QuickCaptureExecutionResult> ExecuteAsync(
        DayWorkspace workspace,
        string input,
        DateTimeOffset occurredAtUtc,
        CancellationToken cancellationToken = default);
}