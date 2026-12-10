namespace TaskTracker.Application.Comments;

/// <summary>A comment left on a task.</summary>
/// <param name="Id">Comment identifier.</param>
/// <param name="TaskId">Identifier of the task the comment belongs to.</param>
/// <param name="AuthorId">Identifier of the user who wrote the comment.</param>
/// <param name="Body">Comment text.</param>
public sealed record CommentDto(Guid Id, Guid TaskId, Guid AuthorId, string Body);
