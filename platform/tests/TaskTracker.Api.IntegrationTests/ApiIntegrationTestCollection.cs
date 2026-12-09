using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[CollectionDefinition("API integration tests")]
public sealed class ApiIntegrationTestCollection : ICollectionFixture<ApiTestFixture>
{
    public const string Name = "API integration tests";
}
