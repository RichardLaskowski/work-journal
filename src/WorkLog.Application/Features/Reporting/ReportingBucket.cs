using System.Collections.Immutable;

namespace WorkLog.Application.Features.Reporting;

public sealed record ReportingBucket(
    string Label,
    long TotalMinutes,
    ImmutableList<ReportingDaySummary> Days);