using Microsoft.Extensions.Logging;
using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Attachments;

public sealed class AttachmentService(
    IAttachmentRepository repository,
    ITaskRepository taskRepository,
    IFileStorage storage,
    AttachmentMapper mapper,
    ILogger<AttachmentService> logger) : IAttachmentService
{
    public async Task<IReadOnlyList<AttachmentDto>> ListByTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        await GetTaskAsync(taskId, cancellationToken);
        var attachments = await repository.ListByTaskAsync(taskId, cancellationToken);
        return [.. attachments.Select(mapper.ToDto)];
    }

    public async Task<AttachmentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var attachment = await repository.GetByIdAsync(id, cancellationToken);
        return attachment is null ? null : mapper.ToDto(attachment);
    }

    public async Task<AttachmentDto> UploadAsync(
        Guid taskId,
        UploadAttachmentModel model,
        CancellationToken cancellationToken = default)
    {
        await GetTaskAsync(taskId, cancellationToken);
        var attachment = mapper.ToEntity(model, taskId);
        await repository.AddAsync(attachment, cancellationToken);

        try
        {
            await storage.UploadAsync(attachment.Id, model.Content, model.ContentType, cancellationToken);
            attachment.IsUploaded = true;
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await DiscardUploadAsync(attachment.Id);
            throw;
        }

        return mapper.ToDto(attachment);
    }

    public async Task<AttachmentContent?> OpenContentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var attachment = await repository.GetByIdAsync(id, cancellationToken);
        if (attachment is null)
        {
            return null;
        }

        var content = await storage.OpenReadAsync(id, cancellationToken);
        return new AttachmentContent(mapper.ToDto(attachment), content);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (await repository.GetByIdAsync(id, cancellationToken) is null
            || !await repository.DeleteAsync(id, cancellationToken))
        {
            return false;
        }

        await storage.DeleteAsync([id], cancellationToken);
        return true;
    }

    public async Task DeleteByTasksAsync(IReadOnlyCollection<Guid> taskIds, CancellationToken cancellationToken = default)
    {
        var ids = await repository.ListIdsByTasksAsync(taskIds, cancellationToken);
        await repository.DeleteByTasksAsync(taskIds, cancellationToken);
        await storage.DeleteAsync(ids, cancellationToken);
    }

    private async Task DiscardUploadAsync(Guid id)
    {
        try
        {
            await storage.DeleteAsync([id], CancellationToken.None);
            await repository.DeleteAsync(id, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not clean up failed upload of attachment {AttachmentId}.", id);
        }
    }

    private async Task<ProjectTask> GetTaskAsync(Guid taskId, CancellationToken cancellationToken) =>
        await taskRepository.GetByIdAsync(taskId, cancellationToken)
            ?? throw new NotFoundException($"Task '{taskId}' was not found.");
}
