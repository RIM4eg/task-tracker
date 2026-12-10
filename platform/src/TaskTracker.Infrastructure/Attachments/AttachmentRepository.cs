using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Attachments;
using TaskTracker.Domain.Attachments;

namespace TaskTracker.Infrastructure.Attachments;

public sealed class AttachmentRepository(TaskTrackerDbContext dbContext) : IAttachmentRepository
{
    public Task<Attachment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Attachments.AsNoTracking().SingleOrDefaultAsync(
            attachment => attachment.Id == id && attachment.IsUploaded, cancellationToken);

    public async Task<IReadOnlyList<Attachment>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        await dbContext.Attachments
            .AsNoTracking()
            .Where(attachment => attachment.TaskId == taskId && attachment.IsUploaded)
            .OrderBy(attachment => attachment.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListIdsByTasksAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default) =>
        await dbContext.Attachments
            .Where(attachment => taskIds.Contains(attachment.TaskId))
            .Select(attachment => attachment.Id)
            .ToListAsync(cancellationToken);

    public Task DeleteByTasksAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default) =>
        dbContext.Attachments
            .Where(attachment => taskIds.Contains(attachment.TaskId))
            .ExecuteDeleteAsync(cancellationToken);

    public async Task AddAsync(Attachment attachment, CancellationToken cancellationToken = default)
    {
        await dbContext.Attachments.AddAsync(attachment, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Attachments
            .Where(attachment => attachment.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}
