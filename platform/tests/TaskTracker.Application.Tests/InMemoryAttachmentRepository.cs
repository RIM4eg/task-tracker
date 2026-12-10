using TaskTracker.Application.Attachments;
using TaskTracker.Domain.Attachments;

namespace TaskTracker.Application.Tests;

internal sealed class InMemoryAttachmentRepository : IAttachmentRepository
{
    public List<Attachment> Attachments { get; } = [];
    public bool FailAdds { get; set; }
    public bool FailSaves { get; set; }

    public Task<Attachment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Attachments.SingleOrDefault(attachment => attachment.Id == id && attachment.IsUploaded));

    public Task<IReadOnlyList<Attachment>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Attachment>>(
            [.. Attachments.Where(attachment => attachment.TaskId == taskId && attachment.IsUploaded)]);

    public Task<IReadOnlyList<Guid>> ListIdsByTasksAsync(
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(
            [.. Attachments.Where(attachment => taskIds.Contains(attachment.TaskId)).Select(attachment => attachment.Id)]);

    public Task AddAsync(Attachment attachment, CancellationToken cancellationToken = default)
    {
        if (FailAdds)
        {
            throw new InvalidOperationException("Database is unavailable.");
        }

        Attachments.Add(attachment);
        return Task.CompletedTask;
    }

    public Task DeleteByTasksAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
    {
        Attachments.RemoveAll(attachment => taskIds.Contains(attachment.TaskId));
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        FailSaves ? throw new InvalidOperationException("Database is unavailable.") : Task.CompletedTask;

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Attachments.RemoveAll(attachment => attachment.Id == id) > 0);

    public Attachment Add(Guid taskId, bool isUploaded = true)
    {
        var attachment = new Attachment
        {
            TaskId = taskId,
            FileName = "plan.pdf",
            ContentType = "application/pdf",
            SizeBytes = 1,
            IsUploaded = isUploaded
        };
        Attachments.Add(attachment);
        return attachment;
    }
}
