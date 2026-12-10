using TaskTracker.Application.Users;

namespace TaskTracker.Application.Projects;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<ProjectDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProjectDto> CreateAsync(CreateProjectModel model, CancellationToken cancellationToken = default);

    Task<ProjectDto?> UpdateAsync(Guid id, UpdateProjectModel model, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserDto>> ListUsersAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task AddUserAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);

    Task RemoveUserAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default);
}
