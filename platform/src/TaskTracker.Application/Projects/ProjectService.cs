using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Tasks;
using TaskTracker.Application.Users;
using TaskTracker.Domain.Projects;

namespace TaskTracker.Application.Projects;

public sealed class ProjectService(
    IProjectRepository repository,
    IUserRepository userRepository,
    ITaskService taskService,
    ProjectMapper mapper,
    UserMapper userMapper) : IProjectService
{
    public async Task<IReadOnlyList<ProjectDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var projects = await repository.ListAsync(cancellationToken);
        return [.. projects.Select(mapper.ToDto)];
    }

    public async Task<ProjectDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await repository.GetByIdAsync(id, cancellationToken);
        return project is null ? null : mapper.ToDto(project);
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectModel model, CancellationToken cancellationToken = default)
    {
        var project = mapper.ToEntity(model);

        await repository.AddAsync(project, cancellationToken);
        return mapper.ToDto(project);
    }

    public async Task<ProjectDto?> UpdateAsync(
        Guid id,
        UpdateProjectModel model,
        CancellationToken cancellationToken = default)
    {
        var project = await repository.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return null;
        }

        mapper.Update(model, project);

        await repository.SaveChangesAsync(cancellationToken);
        return mapper.ToDto(project);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await taskService.DeleteByProjectAsync(id, cancellationToken);
        return await repository.DeleteAsync(id, cancellationToken);
    }

    public async Task<IReadOnlyList<UserDto>> ListUsersAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var project = await GetWithUsersAsync(projectId, cancellationToken);
        return [.. project.Users.Select(userMapper.ToResponse)];
    }

    public async Task AddUserAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var project = await GetWithUsersAsync(projectId, cancellationToken);
        if (project.Users.Any(user => user.Id == userId))
        {
            return;
        }

        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException($"User '{userId}' was not found.");
        project.Users.Add(user);
        await repository.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveUserAsync(Guid projectId, Guid userId, CancellationToken cancellationToken = default)
    {
        var project = await GetWithUsersAsync(projectId, cancellationToken);
        var user = project.Users.SingleOrDefault(user => user.Id == userId)
            ?? throw new NotFoundException($"User '{userId}' is not a member of project '{projectId}'.");
        project.Users.Remove(user);
        await repository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Project> GetWithUsersAsync(Guid projectId, CancellationToken cancellationToken) =>
        await repository.GetWithUsersAsync(projectId, cancellationToken)
            ?? throw new NotFoundException($"Project '{projectId}' was not found.");
}
