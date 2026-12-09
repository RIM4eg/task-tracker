namespace TaskTracker.Domain.Comments;

public sealed class Comment
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid TaskId { get; init; }
    public Guid AuthorId { get; init; }
    public required string Body { get; init; }
}
