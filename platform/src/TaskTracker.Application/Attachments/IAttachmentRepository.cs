using TaskTracker.Domain.Attachments;

namespace TaskTracker.Application.Attachments;

public interface IAttachmentRepository
{
    Task<Attachment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Attachment>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> ListIdsByTasksAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default);

    Task AddAsync(Attachment attachment, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteByTasksAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default);
}
