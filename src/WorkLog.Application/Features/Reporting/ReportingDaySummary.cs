using System.Collections.Immutable;

namespace WorkLog.Application.Features.Reporting;

public sealed record ReportingDaySummary(
    DateOnly Date,
    string Label,
    long TotalMinutes,
    long BillableMinutes,
    ImmutableList<ReportingEntry> Entries);