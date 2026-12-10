using Amazon.S3;
using Amazon.S3.Model;
using TaskTracker.Application.Attachments;

namespace TaskTracker.Infrastructure.Attachments;

public sealed class S3FileStorage(IAmazonS3 client, S3Options options) : IFileStorage
{
    private const int MaxKeysPerDelete = 1000;

    public Task UploadAsync(Guid id, Stream content, string contentType, CancellationToken cancellationToken = default) =>
        client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = options.BucketName,
            Key = id.ToString(),
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false
        }, cancellationToken);

    public async Task<Stream> OpenReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var response = await client.GetObjectAsync(options.BucketName, id.ToString(), cancellationToken);
        return response.ResponseStream;
    }

    public async Task DeleteAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        foreach (var chunk in ids.Chunk(MaxKeysPerDelete))
        {
            await client.DeleteObjectsAsync(new DeleteObjectsRequest
            {
                BucketName = options.BucketName,
                Objects = [.. chunk.Select(id => new KeyVersion { Key = id.ToString() })]
            }, cancellationToken);
        }
    }
}
