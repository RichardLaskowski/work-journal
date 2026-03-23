using WorkLog.Domain.Days;

namespace WorkLog.Application.Features.Migration;

public sealed record MigrationResult(
    DayWorkspace Workspace,
    MigrationSnapshot? Snapshot,
    bool CreatedNewWorkspace);