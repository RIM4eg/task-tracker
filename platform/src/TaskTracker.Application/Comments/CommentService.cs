using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Tasks;
using TaskTracker.Application.Users;

namespace TaskTracker.Application.Comments;

public sealed class CommentService(
    ICommentRepository repository,
    ITaskRepository taskRepository,
    IUserRepository userRepository,
    CommentMapper mapper) : ICommentService
{
    public async Task<IReadOnlyList<CommentDto>> ListByTaskAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        await EnsureTaskExistsAsync(taskId, cancellationToken);
        var comments = await repository.ListByTaskAsync(taskId, cancellationToken);
        return [.. comments.Select(mapper.ToDto)];
    }

    public async Task<CommentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var comment = await repository.GetByIdAsync(id, cancellationToken);
        return comment is null ? null : mapper.ToDto(comment);
    }

    public async Task<CommentDto> AddAsync(
        Guid taskId,
        CreateCommentModel model,
        CancellationToken cancellationToken = default)
    {
        await EnsureTaskExistsAsync(taskId, cancellationToken);
        if (await userRepository.GetByIdAsync(model.AuthorId, cancellationToken) is null)
        {
            throw new NotFoundException($"User '{model.AuthorId}' was not found.");
        }

        var comment = mapper.ToEntity(model, taskId);
        await repository.AddAsync(comment, cancellationToken);
        return mapper.ToDto(comment);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        repository.DeleteAsync(id, cancellationToken);

    private async Task EnsureTaskExistsAsync(Guid taskId, CancellationToken cancellationToken)
    {
        if (await taskRepository.GetByIdAsync(taskId, cancellationToken) is null)
        {
            throw new NotFoundException($"Task '{taskId}' was not found.");
        }
    }
}
