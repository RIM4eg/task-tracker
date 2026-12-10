namespace TaskTracker.Application.Attachments;

public interface IAttachmentService
{
    Task<IReadOnlyList<AttachmentDto>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default);

    Task<AttachmentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AttachmentDto> UploadAsync(Guid taskId, UploadAttachmentModel model, CancellationToken cancellationToken = default);

    Task<AttachmentContent?> OpenContentAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteByTasksAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default);
}
