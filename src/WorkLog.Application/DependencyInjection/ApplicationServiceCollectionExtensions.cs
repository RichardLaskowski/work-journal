using Microsoft.Extensions.DependencyInjection;
using WorkLog.Application.Features.Daily;
using WorkLog.Application.Features.Migration;
using WorkLog.Application.Features.QuickCapture;
using WorkLog.Application.Features.Reporting;
using WorkLog.Application.Features.TimeTracking;

namespace WorkLog.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IDailyWorkspaceService, DailyWorkspaceService>();
        services.AddScoped<ITimerCoordinatorService, TimerCoordinatorService>();
        services.AddScoped<IMigrationService, MigrationService>();
        services.AddScoped<IQuickCaptureService, QuickCaptureService>();
        services.AddScoped<IReportingService, ReportingService>();

        return services;
    }
}