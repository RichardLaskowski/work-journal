using WorkLog.Application.Abstractions.Persistence;
using WorkLog.Domain.Days;

namespace WorkLog.Application.Features.Daily;

public sealed class DailyWorkspaceService : IDailyWorkspaceService
{
    private readonly IWorkLogRepository repository;

    public DailyWorkspaceService(IWorkLogRepository repository)
    {
        this.repository = repository;
    }

    public async ValueTask<DayWorkspace> GetOrCreateAsync(DayId dayId, CancellationToken cancellationToken = default)
    {
        await repository.InitializeAsync(cancellationToken);

        return await repository.GetDayWorkspaceAsync(dayId, cancellationToken)
            ?? DayWorkspace.CreateEmpty(dayId);
    }

    public async ValueTask SaveAsync(DayWorkspace workspace, CancellationToken cancellationToken = default)
    {
        await repository.InitializeAsync(cancellationToken);
        await repository.SaveDayWorkspaceAsync(workspace, cancellationToken);
    }
}