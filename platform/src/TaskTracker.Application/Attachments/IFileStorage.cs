namespace TaskTracker.Application.Attachments;

public interface IFileStorage
{
    Task UploadAsync(Guid id, Stream content, string contentType, CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(Guid id, CancellationToken cancellationToken = default);

    Task DeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
