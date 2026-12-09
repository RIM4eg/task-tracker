using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TaskTracker.Application.Comments;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class CommentsControllerIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task AddCommentSavesItToDatabase()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();

        using var response = await fixture.Client.PostAsJsonAsync($"/api/tasks/{taskId}/comments",
            new CreateCommentModel { AuthorId = authorId, Body = "Checked the rebar." });
        var comment = await response.Content.ReadFromJsonAsync<CommentDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/comments/{comment!.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(new CommentDto(comment.Id, taskId, authorId, "Checked the rebar."), comment);
        Assert.Equal(new CommentRow(taskId, authorId, "Checked the rebar."), await fixture.GetCommentRowAsync(comment.Id));
    }

    [Fact]
    public async Task AddCommentToUnknownTaskReturnsNotFound()
    {
        var (_, authorId) = await AddTaskAndAuthorAsync();

        using var response = await fixture.Client.PostAsJsonAsync($"/api/tasks/{Guid.NewGuid()}/comments",
            new CreateCommentModel { AuthorId = authorId, Body = "Hello" });

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.StartsWith("Task", problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task AddCommentByUnknownAuthorReturnsNotFound()
    {
        var (taskId, _) = await AddTaskAndAuthorAsync();

        using var response = await fixture.Client.PostAsJsonAsync($"/api/tasks/{taskId}/comments",
            new CreateCommentModel { AuthorId = Guid.NewGuid(), Body = "Hello" });

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.StartsWith("User", problem.RootElement.GetProperty("detail").GetString());
        Assert.Empty(await fixture.GetCommentIdsAsync(taskId));
    }

    [Fact]
    public async Task AddCommentRejectsMissingAuthorAndBlankBody()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();

        using var missingAuthor = await fixture.Client.PostAsync($"/api/tasks/{taskId}/comments",
            JsonBody("""{ "body": "Hello" }"""));
        using var blankBody = await fixture.Client.PostAsync($"/api/tasks/{taskId}/comments",
            JsonBody($$"""{ "authorId": "{{authorId}}", "body": "   " }"""));

        using var authorProblem = await AssertProblemAsync(missingAuthor, HttpStatusCode.BadRequest);
        using var bodyProblem = await AssertProblemAsync(blankBody, HttpStatusCode.BadRequest);
        Assert.True(bodyProblem.RootElement.GetProperty("errors").TryGetProperty("Body", out _));
        Assert.Empty(await fixture.GetCommentIdsAsync(taskId));
    }

    [Fact]
    public async Task ListCommentsReturnsOldestFirst()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();
        var now = DateTimeOffset.UtcNow;
        var newer = await fixture.AddCommentAsync(taskId, authorId, "Newer", Guid.CreateVersion7(now.AddSeconds(1)));
        var older = await fixture.AddCommentAsync(taskId, authorId, "Older", Guid.CreateVersion7(now));

        var comments = await fixture.Client.GetFromJsonAsync<CommentDto[]>($"/api/tasks/{taskId}/comments");

        Assert.Equal([older.Id, newer.Id], comments!.Select(comment => comment.Id));
    }

    [Fact]
    public async Task ListCommentsOfUnknownTaskReturnsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/tasks/{Guid.NewGuid()}/comments");

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetCommentReturnsPersistedComment()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();
        var comment = await fixture.AddCommentAsync(taskId, authorId, "Checked the rebar.");

        var response = await fixture.Client.GetFromJsonAsync<CommentDto>($"/api/comments/{comment.Id}");

        Assert.Equal(new CommentDto(comment.Id, taskId, authorId, "Checked the rebar."), response);
    }

    [Fact]
    public async Task GetUnknownCommentReturnsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/comments/{Guid.NewGuid()}");

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteCommentRemovesItFromDatabase()
    {
        var (taskId, authorId) = await AddTaskAndAuthorAsync();
        var comment = await fixture.AddCommentAsync(taskId, authorId, "Temporary");

        using var deleted = await fixture.Client.DeleteAsync($"/api/comments/{comment.Id}");
        using var deletedAgain = await fixture.Client.DeleteAsync($"/api/comments/{comment.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(await fixture.GetCommentRowAsync(comment.Id));
        using var problem = await AssertProblemAsync(deletedAgain, HttpStatusCode.NotFound);
    }

    private async Task<(Guid TaskId, Guid AuthorId)> AddTaskAndAuthorAsync()
    {
        var project = await fixture.AddProjectAsync("Comments");
        var task = await fixture.AddTaskAsync(project.Id, "Inspect");
        var author = await fixture.AddUserAsync("Author", $"comment-{Guid.NewGuid():N}@example.com");
        return (task.Id, author.Id);
    }

    private static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    private static async Task<JsonDocument> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal((int)expectedStatus, body.RootElement.GetProperty("status").GetInt32());
        return body;
    }
}
