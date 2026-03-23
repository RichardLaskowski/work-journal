using System.Collections.Immutable;

namespace WorkLog.Application.Features.Reporting;

public sealed record ReportingResult(
    DateOnly StartDate,
    DateOnly EndDate,
    ReportingRangeKind RangeKind,
    long TotalMinutes,
    long BillableMinutes,
    ImmutableList<string> AvailableProjects,
    ImmutableList<ReportingProjectSummary> ProjectSummaries,
    ImmutableList<ReportingBucket> Buckets);