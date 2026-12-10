namespace TaskTracker.Domain.Attachments;

public sealed class Attachment
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid TaskId { get; init; }
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
    public long SizeBytes { get; init; }
    public bool IsUploaded { get; set; }
}
