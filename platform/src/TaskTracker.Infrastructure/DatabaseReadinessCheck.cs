using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace TaskTracker.Infrastructure;

internal sealed class DatabaseReadinessCheck(NpgsqlDataSource? dataSource = null) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken)
    {
        if (dataSource is null)
        {
            return HealthCheckResult.Unhealthy("Database is not configured.");
        }

        await using var command = dataSource.CreateCommand("SELECT 1");
        await command.ExecuteScalarAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }
}
