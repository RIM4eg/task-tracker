using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TaskTracker.Infrastructure;
using Xunit;

namespace TaskTracker.Infrastructure.Tests;

public sealed class DatabaseConfigurationTests
{
    [Fact]
    public async Task MigrationStartupFailsClearlyWhenDatabaseConnectionIsMissing()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDatabaseInfrastructure(null);
        await using var provider = services.BuildServiceProvider();
        var migrationService = provider.GetServices<IHostedService>()
            .Single(service => service.GetType().Name == "DatabaseMigrationHostedService");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => migrationService.StartAsync(CancellationToken.None));

        Assert.Contains("database connection string is required", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
