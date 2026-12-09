using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

public sealed class ApiTestFixture : IAsyncLifetime
{
    private const string BucketName = "tracker-test-attachments";
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17.12-alpine")
        .WithDatabase("task_tracker_tests")
        .WithUsername("task_tracker")
        .WithPassword("task_tracker")
        .Build();
    private readonly IContainer _s3 = new ContainerBuilder("adobe/s3mock:5.1.0")
        .WithPortBinding(9090, true)
        .WithEnvironment("COM_ADOBE_TESTING_S3MOCK_STORE_INITIAL_BUCKETS", BucketName)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request =>
            request.ForPort(9090).ForPath("/favicon.ico")))
        .Build();
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await _s3.StartAsync();

        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings__Database"] = _postgres.GetConnectionString(),
            ["S3__ServiceUrl"] = $"http://{_s3.Hostname}:{_s3.GetMappedPublicPort(9090)}",
            ["S3__Region"] = "us-east-1",
            ["S3__BucketName"] = BucketName,
            ["S3__UseAnonymousCredentials"] = "true"
        };
        var previousValues = settings.Keys.ToDictionary(key => key, Environment.GetEnvironmentVariable);
        try
        {
            foreach (var (key, value) in settings)
            {
                Environment.SetEnvironmentVariable(key, value);
            }

            _factory = new WebApplicationFactory<Program>();
            Client = _factory.CreateClient();
        }
        finally
        {
            foreach (var (key, value) in previousValues)
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        await _s3.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
