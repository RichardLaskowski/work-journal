namespace WorkLog.Application.Features.Reporting;

public sealed record ReportingQuery(DateOnly FocusDate, ReportingRangeKind RangeKind, string? ProjectSlug, bool BillableOnly);