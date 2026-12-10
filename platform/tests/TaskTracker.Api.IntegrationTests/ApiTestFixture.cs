using Amazon.S3;
using Amazon.S3.Model;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TaskTracker.Application.Attachments;
using TaskTracker.Application.Comments;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Tasks;
using TaskTracker.Application.Users;
using TaskTracker.Domain.Attachments;
using TaskTracker.Domain.Comments;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Tasks;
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

    public async Task<ProjectTask> AddTaskAsync(
        Guid projectId,
        string title,
        Guid? assigneeId = null,
        DateOnly? deadline = null,
        ProjectTaskStatus status = ProjectTaskStatus.Todo)
    {
        var task = new ProjectTask
        {
            ProjectId = projectId,
            Title = title,
            AssigneeId = assigneeId,
            Deadline = deadline,
            Status = status
        };
        await using var scope = _factory!.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ITaskRepository>().AddAsync(task);
        return task;
    }

    public async Task<TaskRow?> GetTaskRowAsync(Guid taskId)
    {
        var dataSource = _factory!.Services.GetRequiredService<NpgsqlDataSource>();
        await using var command = dataSource.CreateCommand(
            "SELECT project_id, title, description, status, assignee_id, deadline FROM tasks WHERE id = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = taskId });
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return null;
        }

        return new TaskRow(
            reader.GetGuid(0),
            reader.GetString(1),
            reader.IsDBNull(2) ? null : reader.GetString(2),
            reader.GetString(3),
            reader.IsDBNull(4) ? null : reader.GetGuid(4),
            reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5));
    }

    public Task<IReadOnlyList<Guid>> GetTaskIdsAsync(Guid projectId) =>
        QueryIdsAsync("SELECT id FROM tasks WHERE project_id = $1 ORDER BY id", projectId);

    public async Task<Comment> AddCommentAsync(Guid taskId, Guid authorId, string body, Guid? id = null)
    {
        var comment = new Comment { Id = id ?? Guid.CreateVersion7(), TaskId = taskId, AuthorId = authorId, Body = body };
        await using var scope = _factory!.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ICommentRepository>().AddAsync(comment);
        return comment;
    }

    public async Task<CommentRow?> GetCommentRowAsync(Guid commentId)
    {
        var dataSource = _factory!.Services.GetRequiredService<NpgsqlDataSource>();
        await using var command = dataSource.CreateCommand("SELECT task_id, author_id, body FROM comments WHERE id = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = commentId });
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new CommentRow(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2))
            : null;
    }

    public Task<IReadOnlyList<Guid>> GetCommentIdsAsync(Guid taskId) =>
        QueryIdsAsync("SELECT id FROM comments WHERE task_id = $1 ORDER BY id", taskId);

    public async Task<Attachment> AddAttachmentRowAsync(
        Guid taskId,
        string fileName,
        long sizeBytes = 1,
        bool isUploaded = true)
    {
        var attachment = new Attachment
        {
            TaskId = taskId,
            FileName = fileName,
            ContentType = "application/pdf",
            SizeBytes = sizeBytes,
            IsUploaded = isUploaded
        };
        await using var scope = _factory!.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IAttachmentRepository>().AddAsync(attachment);
        return attachment;
    }

    public async Task<AttachmentRow?> GetAttachmentRowAsync(Guid attachmentId)
    {
        var dataSource = _factory!.Services.GetRequiredService<NpgsqlDataSource>();
        await using var command = dataSource.CreateCommand(
            "SELECT task_id, file_name, content_type, size_bytes, is_uploaded FROM attachments WHERE id = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = attachmentId });
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new AttachmentRow(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3), reader.GetBoolean(4))
            : null;
    }

    public Task<IReadOnlyList<Guid>> GetAttachmentIdsAsync(Guid taskId) =>
        QueryIdsAsync("SELECT id FROM attachments WHERE task_id = $1 ORDER BY id", taskId);

    public async Task<byte[]?> GetStoredFileAsync(Guid attachmentId)
    {
        var client = _factory!.Services.GetRequiredService<IAmazonS3>();
        try
        {
            using var response = await client.GetObjectAsync(BucketName, attachmentId.ToString());
            using var buffer = new MemoryStream();
            await response.ResponseStream.CopyToAsync(buffer);
            return buffer.ToArray();
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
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

public sealed record TaskRow(
    Guid ProjectId,
    string Title,
    string? Description,
    string Status,
    Guid? AssigneeId,
    DateOnly? Deadline);

public sealed record CommentRow(Guid TaskId, Guid AuthorId, string Body);

public sealed record AttachmentRow(Guid TaskId, string FileName, string ContentType, long SizeBytes, bool IsUploaded);
