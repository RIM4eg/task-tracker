using Microsoft.Extensions.Hosting;
using Npgsql;
using EvolveDb;

namespace TaskTracker.Infrastructure;

internal sealed class DatabaseMigrationHostedService(string? connectionString) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("A database connection string is required to apply database migrations.");
        }

        try
        {
            var evolve = new Evolve(
                new NpgsqlConnection(connectionString),
                message => Console.WriteLine(message))
            {
                EmbeddedResourceAssemblies = [typeof(DatabaseMigrationHostedService).Assembly],
                EmbeddedResourceFilters = ["TaskTracker.Infrastructure.Database.Migrations"],
                IsEraseDisabled = true
            };

            evolve.Migrate();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException("Database migration failed.", exception);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
