using System.Net;
using System.Text.Json;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class ApiHostIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task LiveEndpointReturnsSuccess()
    {
        using var response = await fixture.Client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ReadyEndpointReportsPostgresAndS3AvailabilityAfterStartup()
    {
        using var response = await fixture.Client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocumentIsServedWithLivenessEndpoint()
    {
        using var response = await fixture.Client.GetAsync("/openapi/v1.json");
        var document = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/health/live", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SwaggerUiIsServed()
    {
        using var response = await fixture.Client.GetAsync("/swagger");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiDescribesUserOperationsWithStableOperationIds()
    {
        using var response = await fixture.Client.GetAsync("/openapi/v1.json");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
        var paths = document.RootElement.GetProperty("paths");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("CreateUser", paths.GetProperty("/api/users").GetProperty("post").GetProperty("operationId").GetString());
        Assert.Equal("ListUsers", paths.GetProperty("/api/users").GetProperty("get").GetProperty("operationId").GetString());
        Assert.Equal("GetUserById", paths.GetProperty("/api/users/{id}").GetProperty("get").GetProperty("operationId").GetString());
    }
}
