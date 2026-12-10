using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Tasks;
using TaskTracker.Domain.Users;
using Xunit;

namespace TaskTracker.Application.Tests;

public sealed class TaskServiceTests
{
    private readonly Project _project = new() { Name = "Bridge" };
    private readonly User _member = CreateUser("Member");
    private readonly InMemoryTaskRepository _tasks = new();
    private readonly AttachmentCleanupSpy _attachments = new();

    public TaskServiceTests() => _project.Users.Add(_member);

    [Fact]
    public async Task CreateTrimsTitleAndSavesTaskInProject()
    {
        var service = CreateService();

        var result = await service.CreateAsync(_project.Id, new CreateTaskModel
        {
            Title = "  Pour foundation  ",
            Description = "  Use C30 concrete  ",
            Status = ProjectTaskStatus.InProgress,
            AssigneeId = _member.Id,
            Deadline = new DateOnly(2027, 3, 1)
        });

        var saved = Assert.Single(_tasks.Tasks);
        Assert.Equal(new TaskDto(saved.Id, _project.Id, "Pour foundation", "  Use C30 concrete  ",
            ProjectTaskStatus.InProgress, _member.Id, new DateOnly(2027, 3, 1)), result);
    }

    [Fact]
    public async Task CreateWithoutOptionalValuesCreatesUnassignedTodoTask()
    {
        var result = await CreateService().CreateAsync(_project.Id, new CreateTaskModel { Title = "Survey site" });

        Assert.Equal(ProjectTaskStatus.Todo, result.Status);
        Assert.Null(result.AssigneeId);
        Assert.Null(result.Deadline);
    }

    [Fact]
    public async Task CreateThrowsWhenProjectDoesNotExist()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.CreateAsync(Guid.NewGuid(), new CreateTaskModel { Title = "Orphan" }));
        Assert.Empty(_tasks.Tasks);
    }

    [Fact]
    public async Task CreateThrowsWhenAssigneeDoesNotWorkInProject()
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(_project.Id,
            new CreateTaskModel { Title = "Inspect", AssigneeId = Guid.NewGuid() }));

        Assert.Contains("is not a member", error.Message);
        Assert.Empty(_tasks.Tasks);
    }

    [Fact]
    public async Task UpdateReplacesValuesAndSaves()
    {
        var task = AddTask("Draft drawings");
        var service = CreateService();

        var result = await service.UpdateAsync(task.Id, new UpdateTaskModel
        {
            Title = " Final drawings ",
            Status = ProjectTaskStatus.Done,
            AssigneeId = _member.Id,
            Deadline = new DateOnly(2027, 1, 15)
        });

        Assert.Equal(new TaskDto(task.Id, _project.Id, "Final drawings", null, ProjectTaskStatus.Done,
            _member.Id, new DateOnly(2027, 1, 15)), result);
        Assert.Equal(1, _tasks.SaveCount);
    }

    [Fact]
    public async Task UpdateWithoutAssigneeUnassignsTask()
    {
        var task = AddTask("Inspect", _member.Id);

        var result = await CreateService().UpdateAsync(task.Id, new UpdateTaskModel { Title = "Inspect" });

        Assert.Null(result!.AssigneeId);
        Assert.Null(task.AssigneeId);
    }

    [Fact]
    public async Task UpdateReturnsNullWhenTaskDoesNotExist()
    {
        var service = CreateService();

        Assert.Null(await service.UpdateAsync(Guid.NewGuid(), new UpdateTaskModel { Title = "Missing" }));
        Assert.Equal(0, _tasks.SaveCount);
    }

    [Fact]
    public async Task UpdateThrowsWhenAssigneeDoesNotWorkInProject()
    {
        var task = AddTask("Inspect");
        var service = CreateService();

        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(task.Id,
            new UpdateTaskModel { Title = "Inspect", AssigneeId = Guid.NewGuid() }));
        Assert.Null(task.AssigneeId);
        Assert.Equal(0, _tasks.SaveCount);
    }

    [Fact]
    public async Task ListByProjectReturnsProjectTasks()
    {
        var task = AddTask("Survey");

        var result = await CreateService().ListByProjectAsync(_project.Id);

        Assert.Equal(task.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task ListByProjectThrowsWhenProjectDoesNotExist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ListByProjectAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdReturnsNullWhenTaskDoesNotExist()
    {
        Assert.Null(await CreateService().GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteRemovesTaskAndItsAttachments()
    {
        var task = AddTask("Survey");
        var other = AddTask("Inspect");
        var service = CreateService();

        Assert.True(await service.DeleteAsync(task.Id));
        Assert.Equal([other.Id], _tasks.Tasks.Select(item => item.Id));
        Assert.Equal([task.Id], _attachments.CleanedTaskIds);
    }

    [Fact]
    public async Task DeleteByProjectRemovesProjectTasksAndTheirAttachments()
    {
        var first = AddTask("Survey");
        var second = AddTask("Inspect");
        var elsewhere = new ProjectTask { ProjectId = Guid.NewGuid(), Title = "Elsewhere" };
        _tasks.Tasks.Add(elsewhere);

        await CreateService().DeleteByProjectAsync(_project.Id);

        Assert.Equal([elsewhere.Id], _tasks.Tasks.Select(task => task.Id));
        Assert.Equal([first.Id, second.Id], _attachments.CleanedTaskIds);
    }

    [Fact]
    public async Task DeleteReturnsFalseWhenTaskDoesNotExist()
    {
        Assert.False(await CreateService().DeleteAsync(Guid.NewGuid()));
    }

    private TaskService CreateService() => new(_tasks, new ProjectLookup(_project), _attachments, new TaskMapper());

    private ProjectTask AddTask(string title, Guid? assigneeId = null)
    {
        var task = new ProjectTask { ProjectId = _project.Id, Title = title, AssigneeId = assigneeId };
        _tasks.Tasks.Add(task);
        return task;
    }

    private static User CreateUser(string displayName) => new()
    {
        Id = Guid.NewGuid(),
        DisplayName = displayName,
        Email = $"{Guid.NewGuid():N}@example.com",
        CreatedAtUtc = DateTimeOffset.UnixEpoch
    };

    private sealed class InMemoryTaskRepository : ITaskRepository
    {
        public List<ProjectTask> Tasks { get; } = [];
        public int SaveCount { get; private set; }

        public Task<ProjectTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Tasks.SingleOrDefault(task => task.Id == id));

        public Task<IReadOnlyList<ProjectTask>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProjectTask>>([.. Tasks.Where(task => task.ProjectId == projectId)]);

        public Task AddAsync(ProjectTask task, CancellationToken cancellationToken = default)
        {
            Tasks.Add(task);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Tasks.RemoveAll(task => task.Id == id) > 0);

        public Task DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        {
            Tasks.RemoveAll(task => task.ProjectId == projectId);
            return Task.CompletedTask;
        }
    }

    private sealed class ProjectLookup(Project project) : IProjectRepository
    {
        public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(project.Id == id ? project : null);

        public Task<Project?> GetWithUsersAsync(Guid id, CancellationToken cancellationToken = default) =>
            GetByIdAsync(id, cancellationToken);

        public Task<IReadOnlyList<Project>> ListAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(Project project, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
