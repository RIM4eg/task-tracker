namespace TaskTracker.Application.Comments;

public interface ICommentService
{
    Task<IReadOnlyList<CommentDto>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default);

    Task<CommentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CommentDto> AddAsync(Guid taskId, CreateCommentModel model, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
