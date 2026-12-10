using TaskTracker.Application.Attachments;

namespace TaskTracker.Application.Tests;

internal sealed class InMemoryFileStorage : IFileStorage
{
    public Dictionary<Guid, byte[]> Files { get; } = [];
    public bool FailUploads { get; init; }
    public bool FailDeletes { get; init; }

    public async Task UploadAsync(Guid id, Stream content, string contentType, CancellationToken cancellationToken = default)
    {
        if (FailUploads)
        {
            throw new IOException("Storage is unavailable.");
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        Files[id] = buffer.ToArray();
    }

    public Task<Stream> OpenReadAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult<Stream>(new MemoryStream(Files[id]));

    public Task DeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        if (FailDeletes)
        {
            throw new InvalidOperationException("Storage cannot delete files.");
        }

        foreach (var id in ids)
        {
            Files.Remove(id);
        }

        return Task.CompletedTask;
    }
}
