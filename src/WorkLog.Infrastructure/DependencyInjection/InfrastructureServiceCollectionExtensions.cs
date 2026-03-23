using Microsoft.Extensions.DependencyInjection;
using WorkLog.Application.Abstractions.Persistence;
using WorkLog.Infrastructure.Persistence.IndexedDb;

namespace WorkLog.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IIndexedDbKeyValueStore, JsIndexedDbKeyValueStore>();
        services.AddScoped<IWorkLogRepository, IndexedDbWorkLogRepository>();

        return services;
    }
}