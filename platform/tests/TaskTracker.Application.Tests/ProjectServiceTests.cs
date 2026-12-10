using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Tasks;
using TaskTracker.Application.Users;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Users;
using Xunit;

namespace TaskTracker.Application.Tests;

public sealed class ProjectServiceTests
{
    [Fact]
    public async Task ListMapsAllProjects()
    {
        var projects = new[] { CreateProject("Bridge"), CreateProject("Tunnel") };
        var service = CreateService(projects);

        var result = await service.ListAsync();

        Assert.Equal(projects.Select(ToDto), result);
    }

    [Fact]
    public async Task GetByIdReturnsProjectWhenItExists()
    {
        var project = CreateProject("Bridge", "Steel arch bridge");
        var service = CreateService([project]);

        var result = await service.GetByIdAsync(project.Id);

        Assert.Equal(ToDto(project), result);
    }

    [Fact]
    public async Task GetByIdReturnsNullWhenProjectDoesNotExist()
    {
        var service = CreateService();

        Assert.Null(await service.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CreateTrimsNameAndKeepsDescription()
    {
        var repository = new InMemoryProjectRepository([]);
        var service = CreateService(repository);

        var result = await service.CreateAsync(new CreateProjectModel
        {
            Name = "  Bridge  ",
            Description = "  Steel arch bridge  "
        });

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Bridge", result.Name);
        Assert.Equal("  Steel arch bridge  ", result.Description);
        Assert.Equal(result, ToDto(Assert.Single(repository.Projects)));
    }

    [Fact]
    public async Task UpdateReplacesValuesAndKeepsIdentity()
    {
        var project = CreateProject("Bridge", "Old description");
        var service = CreateService([project]);

        var result = await service.UpdateAsync(project.Id, new UpdateProjectModel { Name = " Tunnel " });

        Assert.NotNull(result);
        Assert.Equal("Tunnel", result.Name);
        Assert.Null(result.Description);
        Assert.Equal(project.Id, result.Id);
    }

    [Fact]
    public async Task UpdateReturnsNullWhenProjectDoesNotExist()
    {
        var service = CreateService();

        Assert.Null(await service.UpdateAsync(Guid.NewGuid(), new UpdateProjectModel { Name = "Bridge" }));
    }

    [Fact]
    public async Task DeleteRemovesExistingProjectAndItsTasks()
    {
        var project = CreateProject("Bridge");
        var repository = new InMemoryProjectRepository([project]);
        var tasks = new TaskCleanupSpy();

        Assert.True(await CreateService(repository, tasks).DeleteAsync(project.Id));
        Assert.Empty(repository.Projects);
        Assert.Equal([project.Id], tasks.CleanedProjectIds);
    }

    [Fact]
    public async Task DeleteReturnsFalseWhenProjectDoesNotExist()
    {
        Assert.False(await CreateService(new InMemoryProjectRepository([])).DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task AddUserAddsUserToProjectAndListUsersReturnsIt()
    {
        var project = CreateProject("Bridge");
        var user = CreateUser("Ada Lovelace");
        var repository = new InMemoryProjectRepository([project], [user]);
        var service = CreateService(repository);

        await service.AddUserAsync(project.Id, user.Id);
        await service.AddUserAsync(project.Id, user.Id);
        var users = await service.ListUsersAsync(project.Id);

        Assert.Same(user, Assert.Single(project.Users));
        Assert.Equal([new UserDto(user.Id, user.DisplayName, user.Email, user.CreatedAtUtc)], users);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task AddUserThrowsWhenUserDoesNotExist()
    {
        var project = CreateProject("Bridge");

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService([project]).AddUserAsync(project.Id, Guid.NewGuid()));

        Assert.StartsWith("User", exception.Message);
        Assert.Empty(project.Users);
    }

    [Fact]
    public async Task MembershipOperationsThrowWhenProjectDoesNotExist()
    {
        var user = CreateUser("Ada Lovelace");
        var service = CreateService(new InMemoryProjectRepository([], [user]));
        var projectId = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(() => service.ListUsersAsync(projectId));
        await Assert.ThrowsAsync<NotFoundException>(() => service.AddUserAsync(projectId, user.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => service.RemoveUserAsync(projectId, user.Id));
    }

    [Fact]
    public async Task RemoveUserRemovesUserFromProject()
    {
        var project = CreateProject("Bridge");
        var user = CreateUser("Ada Lovelace");
        project.Users.Add(user);
        var repository = new InMemoryProjectRepository([project], [user]);

        await CreateService(repository).RemoveUserAsync(project.Id, user.Id);

        Assert.Empty(project.Users);
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task RemoveUserThrowsWhenUserIsNotMember()
    {
        var project = CreateProject("Bridge");

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService([project]).RemoveUserAsync(project.Id, Guid.NewGuid()));
    }

    private static ProjectService CreateService(IEnumerable<Project>? projects = null) =>
        CreateService(new InMemoryProjectRepository(projects ?? []));

    private static ProjectService CreateService(InMemoryProjectRepository repository, ITaskService? tasks = null) =>
        new(repository, new UserLookup(repository.Users), tasks ?? new TaskCleanupSpy(), new ProjectMapper(), new UserMapper());

    private static User CreateUser(string displayName) => new()
    {
        Id = Guid.NewGuid(),
        DisplayName = displayName,
        Email = $"{Guid.NewGuid():N}@example.com",
        CreatedAtUtc = DateTimeOffset.UnixEpoch
    };

    private static Project CreateProject(string name, string? description = null) =>
        new() { Name = name, Description = description };

    private static ProjectDto ToDto(Project project) =>
        new(project.Id, project.Name, project.Description);

    private sealed class InMemoryProjectRepository(IEnumerable<Project> projects, IEnumerable<User>? users = null)
        : IProjectRepository
    {
        public List<Project> Projects { get; } = [.. projects];
        public List<User> Users { get; } = [.. users ?? []];
        public int SaveCount { get; private set; }

        public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Projects.SingleOrDefault(project => project.Id == id));

        public Task<Project?> GetWithUsersAsync(Guid id, CancellationToken cancellationToken = default) =>
            GetByIdAsync(id, cancellationToken);

        public Task<IReadOnlyList<Project>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Project>>(Projects);

        public Task AddAsync(Project project, CancellationToken cancellationToken = default)
        {
            Projects.Add(project);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Projects.RemoveAll(project => project.Id == id) > 0);
    }

    private sealed class TaskCleanupSpy : ITaskService
    {
        public List<Guid> CleanedProjectIds { get; } = [];

        public Task DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
        {
            CleanedProjectIds.Add(projectId);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<TaskDto>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<TaskDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskDto> CreateAsync(Guid projectId, CreateTaskModel model, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<TaskDto?> UpdateAsync(Guid id, UpdateTaskModel model, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class UserLookup(IReadOnlyList<User> users) : IUserRepository
    {
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(users.SingleOrDefault(user => user.Id == id));

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(User user, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Project>> ListProjectsAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
