using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Comments;
using TaskTracker.Domain.Comments;

namespace TaskTracker.Infrastructure.Comments;

public sealed class CommentRepository(TaskTrackerDbContext dbContext) : ICommentRepository
{
    public Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Comments.AsNoTracking().SingleOrDefaultAsync(comment => comment.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Comment>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        await dbContext.Comments
            .AsNoTracking()
            .Where(comment => comment.TaskId == taskId)
            .OrderBy(comment => comment.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Comment comment, CancellationToken cancellationToken = default)
    {
        await dbContext.Comments.AddAsync(comment, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Comments
            .Where(comment => comment.Id == id)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}
