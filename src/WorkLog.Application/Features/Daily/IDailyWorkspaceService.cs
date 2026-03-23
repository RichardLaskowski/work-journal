using WorkLog.Domain.Days;

namespace WorkLog.Application.Features.Daily;

public interface IDailyWorkspaceService
{
    ValueTask<DayWorkspace> GetOrCreateAsync(DayId dayId, CancellationToken cancellationToken = default);

    ValueTask SaveAsync(DayWorkspace workspace, CancellationToken cancellationToken = default);
}