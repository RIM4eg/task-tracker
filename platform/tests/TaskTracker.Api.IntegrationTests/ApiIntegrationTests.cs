using Xunit;

namespace TaskTracker.Api.IntegrationTests;

public sealed class ApiIntegrationTests(ApiTestFixture fixture) : IClassFixture<ApiTestFixture>
{
    [Fact]
    public async Task LiveEndpointReturnsSuccess()
    {
        using var response = await fixture.Client.GetAsync("/health/live");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ReadyEndpointReportsPostgresAndS3AvailabilityAfterStartup()
    {
        using var response = await fixture.Client.GetAsync("/health/ready");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocumentIsServedWithLivenessEndpoint()
    {
        using var response = await fixture.Client.GetAsync("/openapi/v1.json");
        var document = await response.Content.ReadAsStringAsync();

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/health/live", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SwaggerUiIsServed()
    {
        using var response = await fixture.Client.GetAsync("/swagger");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }
}
