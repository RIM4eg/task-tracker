using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Users;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Users;
using Xunit;

namespace TaskTracker.Application.Tests;

public sealed class UserServiceTests
{
    [Fact]
    public async Task GetByIdReturnsUserResponseWhenRepositoryFindsUser()
    {
        var user = CreateUser("Ada Lovelace", "ada@example.com");
        var service = CreateService([user]);

        var result = await service.GetByIdAsync(user.Id);

        Assert.Equal(new UserDto(user.Id, user.DisplayName, user.Email, user.CreatedAtUtc), result);
    }

    [Fact]
    public async Task GetByIdReturnsNullWhenUserDoesNotExist()
    {
        var service = CreateService();

        var result = await service.GetByIdAsync(Guid.NewGuid());

        Assert.Null(result);
    }

    [Fact]
    public async Task ListMapsAllUsersToResponses()
    {
        var users = new[]
        {
            CreateUser("Ada Lovelace", "ada@example.com"),
            CreateUser("Grace Hopper", "grace@example.com")
        };
        var service = CreateService(users);

        var result = await service.ListAsync();

        Assert.Equal(users.Select(user => new UserDto(user.Id, user.DisplayName, user.Email, user.CreatedAtUtc)), result);
    }

    [Fact]
    public async Task CreatePersistsAndReturnsNormalizedRequestValues()
    {
        var service = CreateService();

        var result = await service.CreateAsync(new CreateUserModel
        {
            DisplayName = " Ada Lovelace ",
            Email = " ADA@EXAMPLE.COM "
        });

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Ada Lovelace", result.DisplayName);
        Assert.Equal("ada@example.com", result.Email);
        Assert.Equal(result, await service.GetByIdAsync(result.Id));
    }

    [Fact]
    public async Task CreateSurfacesDuplicateEmailAsApplicationConflict()
    {
        var service = CreateService([CreateUser("Ada Lovelace", "ada@example.com")]);

        await Assert.ThrowsAsync<ConflictException>(
            () => service.CreateAsync(new CreateUserModel { DisplayName = "Another Ada", Email = "ADA@EXAMPLE.COM" }));
    }

    [Fact]
    public async Task ListProjectsReturnsProjectsOfUser()
    {
        var user = CreateUser("Ada Lovelace", "ada@example.com");
        var project = new Project { Name = "Bridge" };
        var repository = new InMemoryUserRepository([user]);
        repository.UserProjects[user.Id] = [project];

        var result = await CreateService(repository).ListProjectsAsync(user.Id);

        Assert.Equal([new ProjectDto(project.Id, project.Name, project.Description)], result);
    }

    [Fact]
    public async Task ListProjectsThrowsWhenUserDoesNotExist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ListProjectsAsync(Guid.NewGuid()));
    }

    private sealed class InMemoryUserRepository : IUserRepository
    {
        public Dictionary<Guid, List<Project>> UserProjects { get; } = [];

        private readonly List<User> _users;

        public InMemoryUserRepository(IEnumerable<User> users) => _users = [.. users];

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.SingleOrDefault(user => user.Id == id));

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.SingleOrDefault(user => user.Email == email));

        public Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<User>>(_users);

        public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
            _users.Any(existing => existing.Email == user.Email)
                ? throw new ConflictException($"A user with email '{user.Email}' already exists.")
                : AddAsyncCore(user);

        private Task AddAsyncCore(User user)
        {
            _users.Add(user);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Project>> ListProjectsAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Project>>(UserProjects.GetValueOrDefault(userId) ?? []);
    }

    private static UserService CreateService(IEnumerable<User>? users = null) =>
        CreateService(new InMemoryUserRepository(users ?? []));

    private static UserService CreateService(InMemoryUserRepository repository) =>
        new(repository, new UserMapper(), new ProjectMapper());

    private static User CreateUser(string displayName, string email) => new()
    {
        Id = Guid.NewGuid(),
        DisplayName = displayName,
        Email = email,
        CreatedAtUtc = DateTimeOffset.UtcNow
    };
}
