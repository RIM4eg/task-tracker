using TaskTracker.Application.Comments;
using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Tasks;
using TaskTracker.Application.Users;
using TaskTracker.Domain.Comments;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Tasks;
using TaskTracker.Domain.Users;
using Xunit;

namespace TaskTracker.Application.Tests;

public sealed class CommentServiceTests
{
    private readonly ProjectTask _task = new() { ProjectId = Guid.NewGuid(), Title = "Inspect" };
    private readonly User _author = new()
    {
        Id = Guid.NewGuid(),
        DisplayName = "Author",
        Email = "author@example.com",
        CreatedAtUtc = DateTimeOffset.UnixEpoch
    };
    private readonly InMemoryCommentRepository _comments = new();

    [Fact]
    public async Task AddSavesCommentOnTaskAsSent()
    {
        var result = await CreateService().AddAsync(_task.Id,
            new CreateCommentModel { AuthorId = _author.Id, Body = "  Checked the rebar.  " });

        var saved = Assert.Single(_comments.Comments);
        Assert.Equal(new CommentDto(saved.Id, _task.Id, _author.Id, "  Checked the rebar.  "), result);
    }

    [Fact]
    public async Task AddThrowsWhenTaskDoesNotExist()
    {
        var error = await Assert.ThrowsAsync<NotFoundException>(() => CreateService().AddAsync(Guid.NewGuid(),
            new CreateCommentModel { AuthorId = _author.Id, Body = "Hello" }));

        Assert.StartsWith("Task", error.Message);
        Assert.Empty(_comments.Comments);
    }

    [Fact]
    public async Task AddThrowsWhenAuthorDoesNotExist()
    {
        var error = await Assert.ThrowsAsync<NotFoundException>(() => CreateService().AddAsync(_task.Id,
            new CreateCommentModel { AuthorId = Guid.NewGuid(), Body = "Hello" }));

        Assert.StartsWith("User", error.Message);
        Assert.Empty(_comments.Comments);
    }

    [Fact]
    public async Task ListByTaskReturnsTaskComments()
    {
        var comment = new Comment { TaskId = _task.Id, AuthorId = _author.Id, Body = "First" };
        _comments.Comments.Add(comment);

        var result = await CreateService().ListByTaskAsync(_task.Id);

        Assert.Equal([new CommentDto(comment.Id, _task.Id, _author.Id, "First")], result);
    }

    [Fact]
    public async Task ListByTaskThrowsWhenTaskDoesNotExist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ListByTaskAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByIdReturnsCommentOrNull()
    {
        var comment = new Comment { TaskId = _task.Id, AuthorId = _author.Id, Body = "First" };
        _comments.Comments.Add(comment);
        var service = CreateService();

        Assert.Equal(new CommentDto(comment.Id, _task.Id, _author.Id, "First"), await service.GetByIdAsync(comment.Id));
        Assert.Null(await service.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteRemovesComment()
    {
        var comment = new Comment { TaskId = _task.Id, AuthorId = _author.Id, Body = "Temporary" };
        _comments.Comments.Add(comment);
        var service = CreateService();

        Assert.True(await service.DeleteAsync(comment.Id));
        Assert.False(await service.DeleteAsync(comment.Id));
        Assert.Empty(_comments.Comments);
    }

    private CommentService CreateService() =>
        new(_comments, new TaskLookup(_task), new UserLookup(_author), new CommentMapper());

    private sealed class InMemoryCommentRepository : ICommentRepository
    {
        public List<Comment> Comments { get; } = [];

        public Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Comments.SingleOrDefault(comment => comment.Id == id));

        public Task<IReadOnlyList<Comment>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Comment>>([.. Comments.Where(comment => comment.TaskId == taskId)]);

        public Task AddAsync(Comment comment, CancellationToken cancellationToken = default)
        {
            Comments.Add(comment);
            return Task.CompletedTask;
        }

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Comments.RemoveAll(comment => comment.Id == id) > 0);
    }

    private sealed class TaskLookup(ProjectTask task) : ITaskRepository
    {
        public Task<ProjectTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(task.Id == id ? task : null);

        public Task<IReadOnlyList<ProjectTask>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(ProjectTask task, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class UserLookup(User user) : IUserRepository
    {
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(user.Id == id ? user : null);

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(User user, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Project>> ListProjectsAsync(Guid userId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
