using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Projects;
using TaskTracker.Domain.Projects;

namespace TaskTracker.Infrastructure.Projects;

public sealed class ProjectRepository(TaskTrackerDbContext dbContext) : IProjectRepository
{
    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Projects.SingleOrDefaultAsync(project => project.Id == id, cancellationToken);

    public Task<Project?> GetWithUsersAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Projects
            .Include(project => project.Users.OrderBy(user => user.DisplayName).ThenBy(user => user.Id))
            .SingleOrDefaultAsync(project => project.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Project>> ListAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Projects
            .AsNoTracking()
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        await dbContext.Projects.AddAsync(project, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Projects
            .Where(project => project.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}
