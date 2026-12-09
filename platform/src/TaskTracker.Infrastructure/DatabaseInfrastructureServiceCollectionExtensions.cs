using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace TaskTracker.Infrastructure;

public static class DatabaseInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddDatabaseInfrastructure(
        this IServiceCollection services,
        string? connectionString)
    {
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        }

        services.AddHostedService(_ => new DatabaseMigrationHostedService(connectionString));
        services.AddHealthChecks()
            .AddCheck<DatabaseReadinessCheck>("database", timeout: TimeSpan.FromSeconds(3));

        return services;
    }
}
