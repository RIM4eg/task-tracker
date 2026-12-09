using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Comments;
using TaskTracker.Application.Tasks;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class CommentRepositoryIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task RepositoryPersistsComments()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();

        var comment = await fixture.AddCommentAsync(taskId, authorId, "Checked the rebar.");

        Assert.Equal(new CommentRow(taskId, authorId, "Checked the rebar."), await fixture.GetCommentRowAsync(comment.Id));
    }

    [Fact]
    public async Task ListByTaskReturnsOldestFirstAndSkipsOtherTasks()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();
        var (otherTaskId, _) = await AddTaskAndAuthorAsync();
        var now = DateTimeOffset.UtcNow;
        var newer = await fixture.AddCommentAsync(taskId, authorId, "Newer", Guid.CreateVersion7(now.AddSeconds(1)));
        var older = await fixture.AddCommentAsync(taskId, authorId, "Older", Guid.CreateVersion7(now));
        await fixture.AddCommentAsync(otherTaskId, authorId, "Elsewhere");
        await using var scope = fixture.Services.CreateAsyncScope();

        var comments = await scope.ServiceProvider.GetRequiredService<ICommentRepository>().ListByTaskAsync(taskId);

        Assert.Equal([older.Id, newer.Id], comments.Select(comment => comment.Id));
    }

    [Fact]
    public async Task DatabaseRejectsBlankBodiesAndUnknownAuthors()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AddCommentAsync(taskId, authorId, "   "));
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AddCommentAsync(taskId, Guid.NewGuid(), "Ghost"));
        Assert.Empty(await fixture.GetCommentIdsAsync(taskId));
    }

    [Fact]
    public async Task DeletingTaskDeletesItsComments()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();
        var comment = await fixture.AddCommentAsync(taskId, authorId, "Soon gone");
        await using var scope = fixture.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<ITaskRepository>().DeleteAsync(taskId);

        Assert.Null(await fixture.GetCommentRowAsync(comment.Id));
    }

    private async Task<(Guid TaskId, Guid AuthorId)> AddTaskAndAuthorAsync()
    {
        var project = await fixture.AddProjectAsync("Comments");
        var task = await fixture.AddTaskAsync(project.Id, "Inspect");
        var author = await fixture.AddUserAsync("Author", $"comment-{Guid.NewGuid():N}@example.com");
        return (task.Id, author.Id);
    }
}
