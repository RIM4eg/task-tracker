using TaskTracker.Application.Projects;

namespace TaskTracker.Application.Users;

public interface IUserService
{
    Task<UserDto> CreateAsync(CreateUserModel request, CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectDto>> ListProjectsAsync(Guid userId, CancellationToken cancellationToken = default);
}
