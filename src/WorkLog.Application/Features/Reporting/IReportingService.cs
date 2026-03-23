namespace WorkLog.Application.Features.Reporting;

public interface IReportingService
{
    ValueTask<ReportingResult> GetReportAsync(ReportingQuery query, CancellationToken cancellationToken = default);
}