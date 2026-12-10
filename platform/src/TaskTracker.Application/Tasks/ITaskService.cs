namespace TaskTracker.Application.Tasks;

public interface ITaskService
{
    Task<IReadOnlyList<TaskDto>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<TaskDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TaskDto> CreateAsync(Guid projectId, CreateTaskModel model, CancellationToken cancellationToken = default);

    Task<TaskDto?> UpdateAsync(Guid id, UpdateTaskModel model, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
