using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Projects;

namespace TaskTracker.Application.Tasks;

public sealed class TaskService(
    ITaskRepository repository,
    IProjectRepository projectRepository,
    TaskMapper mapper) : ITaskService
{
    public async Task<IReadOnlyList<TaskDto>> ListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        if (await projectRepository.GetByIdAsync(projectId, cancellationToken) is null)
        {
            throw ProjectNotFound(projectId);
        }

        var tasks = await repository.ListByProjectAsync(projectId, cancellationToken);
        return [.. tasks.Select(mapper.ToDto)];
    }

    public async Task<TaskDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var task = await repository.GetByIdAsync(id, cancellationToken);
        return task is null ? null : mapper.ToDto(task);
    }

    public async Task<TaskDto> CreateAsync(
        Guid projectId,
        CreateTaskModel model,
        CancellationToken cancellationToken = default)
    {
        await EnsureAssigneeWorksInProjectAsync(projectId, model.AssigneeId, cancellationToken);
        var task = mapper.ToEntity(model, projectId);

        await repository.AddAsync(task, cancellationToken);
        return mapper.ToDto(task);
    }

    public async Task<TaskDto?> UpdateAsync(
        Guid id,
        UpdateTaskModel model,
        CancellationToken cancellationToken = default)
    {
        var task = await repository.GetByIdAsync(id, cancellationToken);
        if (task is null)
        {
            return null;
        }

        await EnsureAssigneeWorksInProjectAsync(task.ProjectId, model.AssigneeId, cancellationToken);
        mapper.Update(model, task);

        await repository.SaveChangesAsync(cancellationToken);
        return mapper.ToDto(task);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        repository.DeleteAsync(id, cancellationToken);

    private async Task EnsureAssigneeWorksInProjectAsync(
        Guid projectId,
        Guid? assigneeId,
        CancellationToken cancellationToken)
    {
        var project = await projectRepository.GetWithUsersAsync(projectId, cancellationToken)
            ?? throw ProjectNotFound(projectId);
        if (assigneeId is { } userId && project.Users.All(user => user.Id != userId))
        {
            throw new ConflictException($"User '{userId}' is not a member of project '{projectId}'.");
        }
    }

    private static NotFoundException ProjectNotFound(Guid projectId) =>
        new($"Project '{projectId}' was not found.");
}
