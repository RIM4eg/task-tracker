using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Infrastructure.Tasks;

public sealed class TaskRepository(TaskTrackerDbContext dbContext) : ITaskRepository
{
    public Task<ProjectTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Tasks.SingleOrDefaultAsync(task => task.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProjectTask>> ListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.ProjectId == projectId)
            .OrderBy(task => task.Deadline == null)
            .ThenBy(task => task.Deadline)
            .ThenBy(task => task.Title)
            .ThenBy(task => task.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(ProjectTask task, CancellationToken cancellationToken = default)
    {
        await dbContext.Tasks.AddAsync(task, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Tasks
            .Where(task => task.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;

    public Task DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) =>
        dbContext.Tasks
            .Where(task => task.ProjectId == projectId)
            .ExecuteDeleteAsync(cancellationToken);
}
