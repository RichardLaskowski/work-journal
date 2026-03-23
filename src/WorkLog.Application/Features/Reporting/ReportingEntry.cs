using System.Collections.Immutable;

namespace WorkLog.Application.Features.Reporting;

public sealed record ReportingEntry(
    DateOnly Date,
    string Title,
    string? ProjectSlug,
    long Minutes,
    bool IsBillable,
    ImmutableList<string> Tags);