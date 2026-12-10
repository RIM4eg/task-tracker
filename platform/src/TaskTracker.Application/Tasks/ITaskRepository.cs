using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

public interface ITaskRepository
{
    Task<ProjectTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectTask>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task AddAsync(ProjectTask task, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
