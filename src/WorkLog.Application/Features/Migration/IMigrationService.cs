using WorkLog.Domain.Days;

namespace WorkLog.Application.Features.Migration;

public interface IMigrationService
{
    ValueTask<MigrationResult> EnsureWorkspaceForDayAsync(DayId targetDayId, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken = default);
}