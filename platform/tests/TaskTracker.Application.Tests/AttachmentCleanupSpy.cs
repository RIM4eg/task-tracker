using TaskTracker.Application.Attachments;

namespace TaskTracker.Application.Tests;

internal sealed class AttachmentCleanupSpy : IAttachmentService
{
    public List<Guid> CleanedTaskIds { get; } = [];

    public Task DeleteByTasksAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
    {
        CleanedTaskIds.AddRange(taskIds);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AttachmentDto>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AttachmentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AttachmentDto> UploadAsync(Guid taskId, UploadAttachmentModel model, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<AttachmentContent?> OpenContentAsync(Guid id, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
