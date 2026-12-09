using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Users;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Users;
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
    public IServiceProvider Services => _factory!.Services;

    public async Task<User> AddUserAsync(string displayName, string email)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            DisplayName = displayName,
            Email = email,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        await using var scope = _factory!.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        await repository.AddAsync(user);
        return user;
    }

    public async Task<Project> AddProjectAsync(string name, string? description = null)
    {
        var project = new Project { Name = name, Description = description };
        await using var scope = _factory!.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
        await repository.AddAsync(project);
        return project;
    }

    public async Task AddMemberAsync(Guid projectId, Guid userId)
    {
        await using var scope = _factory!.Services.CreateAsyncScope();
        var projects = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
        var project = await projects.GetWithUsersAsync(projectId) ?? throw new InvalidOperationException("Unknown project.");
        if (project.Users.All(user => user.Id != userId))
        {
            var user = await scope.ServiceProvider.GetRequiredService<IUserRepository>().GetByIdAsync(userId)
                ?? throw new InvalidOperationException("Unknown user.");
            project.Users.Add(user);
            await projects.SaveChangesAsync();
        }
    }

    public Task<IReadOnlyList<Guid>> GetMembershipUserIdsAsync(Guid projectId) =>
        QueryIdsAsync("SELECT user_id FROM project_members WHERE project_id = $1 ORDER BY user_id", projectId);

    public Task<IReadOnlyList<Guid>> GetMembershipProjectIdsAsync(Guid userId) =>
        QueryIdsAsync("SELECT project_id FROM project_members WHERE user_id = $1 ORDER BY project_id", userId);

    private async Task<IReadOnlyList<Guid>> QueryIdsAsync(string sql, Guid id)
    {
        var dataSource = _factory!.Services.GetRequiredService<NpgsqlDataSource>();
        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter { Value = id });
        await using var reader = await command.ExecuteReaderAsync();
        var ids = new List<Guid>();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }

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
