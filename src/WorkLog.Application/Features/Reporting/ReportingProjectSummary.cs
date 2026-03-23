using System.Collections.Immutable;

namespace WorkLog.Application.Features.Reporting;

public sealed record ReportingProjectSummary(
    string ProjectSlug,
    long TotalMinutes,
    long BillableMinutes,
    int EntryCount,
    ImmutableList<string> TopTags);