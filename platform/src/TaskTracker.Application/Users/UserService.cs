using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Projects;

namespace TaskTracker.Application.Users;

public sealed class UserService(IUserRepository repository, UserMapper mapper, ProjectMapper projectMapper) : IUserService
{
    public async Task<UserDto> CreateAsync(CreateUserModel createUserModel, CancellationToken cancellationToken = default)
    {
        var normalizedModel = createUserModel with
        {
            DisplayName = createUserModel.DisplayName.Trim(),
            Email = createUserModel.Email.Trim().ToLowerInvariant()
        };

        var existingUser = await repository.GetByEmailAsync(normalizedModel.Email, cancellationToken);
        if (existingUser is not null)
        {
            throw new ConflictException($"A user with email '{normalizedModel.Email}' already exists.");
        }

        var user = mapper.ToEntity(normalizedModel, Guid.NewGuid(), DateTimeOffset.UtcNow);
        await repository.AddAsync(user, cancellationToken);
        return mapper.ToResponse(user);
    }

    public async Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await repository.GetByIdAsync(id, cancellationToken);
        return user is null ? null : mapper.ToResponse(user);
    }

    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var users = await repository.ListAsync(cancellationToken);
        return [.. users.Select(mapper.ToResponse)];
    }

    public async Task<IReadOnlyList<ProjectDto>> ListProjectsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (await repository.GetByIdAsync(userId, cancellationToken) is null)
        {
            throw new NotFoundException($"User '{userId}' was not found.");
        }

        var projects = await repository.ListProjectsAsync(userId, cancellationToken);
        return [.. projects.Select(projectMapper.ToDto)];
    }
}
