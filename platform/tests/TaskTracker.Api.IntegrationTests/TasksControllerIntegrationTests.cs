using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class TasksControllerIntegrationTests(ApiTestFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task CreateTaskSavesTaskToDatabase()
    {
        var (projectId, memberId) = await AddProjectWithMemberAsync();

        using var response = await fixture.Client.PostAsJsonAsync($"/api/projects/{projectId}/tasks", new CreateTaskModel
        {
            Title = "  Pour foundation  ",
            Description = "Use C30 concrete",
            Status = ProjectTaskStatus.InProgress,
            AssigneeId = memberId,
            Deadline = new DateOnly(2027, 3, 1)
        }, Json);
        var task = await response.Content.ReadFromJsonAsync<TaskDto>(Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/tasks/{task!.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(new TaskDto(task.Id, projectId, "Pour foundation", "Use C30 concrete", ProjectTaskStatus.InProgress,
            memberId, new DateOnly(2027, 3, 1)), task);
        Assert.Equal(new TaskRow(projectId, "Pour foundation", "Use C30 concrete", "InProgress", memberId,
            new DateOnly(2027, 3, 1)), await fixture.GetTaskRowAsync(task.Id));
    }

    [Fact]
    public async Task TasksUseStatusNamesInJson()
    {
        var project = await fixture.AddProjectAsync("Status names");

        using var response = await fixture.Client.PostAsync($"/api/projects/{project.Id}/tasks", JsonBody(
            """{ "title": "Inspect", "status": "Done", "deadline": "2027-01-15" }"""));
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Done", body.RootElement.GetProperty("status").GetString());
        Assert.Equal("2027-01-15", body.RootElement.GetProperty("deadline").GetString());
    }

    [Fact]
    public async Task CreateTaskRejectsUnknownStatusAndBlankTitle()
    {
        var project = await fixture.AddProjectAsync("Invalid tasks");

        using var unknownStatus = await fixture.Client.PostAsync($"/api/projects/{project.Id}/tasks",
            JsonBody("""{ "title": "Inspect", "status": "Blocked" }"""));
        using var blankTitle = await fixture.Client.PostAsync($"/api/projects/{project.Id}/tasks",
            JsonBody("""{ "title": "" }"""));

        using var statusProblem = await AssertProblemAsync(unknownStatus, HttpStatusCode.BadRequest);
        using var titleProblem = await AssertProblemAsync(blankTitle, HttpStatusCode.BadRequest);
        Assert.True(titleProblem.RootElement.GetProperty("errors").TryGetProperty("Title", out _));
        Assert.Empty(await fixture.GetTaskIdsAsync(project.Id));
    }

    [Fact]
    public async Task CreateTaskInUnknownProjectReturnsNotFound()
    {
        using var response = await fixture.Client.PostAsJsonAsync($"/api/projects/{Guid.NewGuid()}/tasks",
            new CreateTaskModel { Title = "Orphan" }, Json);

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.Contains("Project", problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task CreateTaskForUserOutsideProjectReturnsConflict()
    {
        var project = await fixture.AddProjectAsync("Outsiders");
        var stranger = await fixture.AddUserAsync("Stranger", $"stranger-{Guid.NewGuid():N}@example.com");

        using var response = await fixture.Client.PostAsJsonAsync($"/api/projects/{project.Id}/tasks",
            new CreateTaskModel { Title = "Inspect", AssigneeId = stranger.Id }, Json);

        using var problem = await AssertProblemAsync(response, HttpStatusCode.Conflict);
        Assert.Contains("is not a member", problem.RootElement.GetProperty("detail").GetString());
        Assert.Empty(await fixture.GetTaskIdsAsync(project.Id));
    }

    [Fact]
    public async Task ListProjectTasksReturnsOnlyThatProjectsTasksInDeadlineOrder()
    {
        var project = await fixture.AddProjectAsync("Board");
        var other = await fixture.AddProjectAsync("Other board");
        var undated = await fixture.AddTaskAsync(project.Id, "Undated");
        var dated = await fixture.AddTaskAsync(project.Id, "Dated", deadline: new DateOnly(2027, 2, 1));
        await fixture.AddTaskAsync(other.Id, "Elsewhere");

        var tasks = await fixture.Client.GetFromJsonAsync<TaskDto[]>($"/api/projects/{project.Id}/tasks", Json);

        Assert.Equal([dated.Id, undated.Id], tasks!.Select(task => task.Id));
    }

    [Fact]
    public async Task ListTasksOfUnknownProjectReturnsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/projects/{Guid.NewGuid()}/tasks");

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTaskReturnsPersistedTask()
    {
        var project = await fixture.AddProjectAsync("Get task");
        var task = await fixture.AddTaskAsync(project.Id, "Inspect", deadline: new DateOnly(2027, 5, 5));

        var response = await fixture.Client.GetFromJsonAsync<TaskDto>($"/api/tasks/{task.Id}", Json);

        Assert.Equal(new TaskDto(task.Id, project.Id, "Inspect", null, ProjectTaskStatus.Todo, null,
            new DateOnly(2027, 5, 5)), response);
    }

    [Fact]
    public async Task GetUnknownTaskReturnsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/tasks/{Guid.NewGuid()}");

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateTaskChangesStatusAndAssigneeInDatabase()
    {
        var (projectId, memberId) = await AddProjectWithMemberAsync();
        var task = await fixture.AddTaskAsync(projectId, "Draft drawings");

        using var response = await fixture.Client.PutAsJsonAsync($"/api/tasks/{task.Id}", new UpdateTaskModel
        {
            Title = "Final drawings",
            Status = ProjectTaskStatus.Done,
            AssigneeId = memberId,
            Deadline = new DateOnly(2027, 1, 15)
        }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new TaskRow(projectId, "Final drawings", null, "Done", memberId, new DateOnly(2027, 1, 15)),
            await fixture.GetTaskRowAsync(task.Id));
    }

    [Fact]
    public async Task UpdateTaskForUserOutsideProjectReturnsConflictAndKeepsTask()
    {
        var (projectId, memberId) = await AddProjectWithMemberAsync();
        var stranger = await fixture.AddUserAsync("Stranger", $"stranger-{Guid.NewGuid():N}@example.com");
        var task = await fixture.AddTaskAsync(projectId, "Inspect", memberId);

        using var response = await fixture.Client.PutAsJsonAsync($"/api/tasks/{task.Id}",
            new UpdateTaskModel { Title = "Changed", AssigneeId = stranger.Id }, Json);

        using var problem = await AssertProblemAsync(response, HttpStatusCode.Conflict);
        Assert.Equal(new TaskRow(projectId, "Inspect", null, "Todo", memberId, null), await fixture.GetTaskRowAsync(task.Id));
    }

    [Fact]
    public async Task UpdateUnknownTaskReturnsNotFound()
    {
        using var response = await fixture.Client.PutAsJsonAsync($"/api/tasks/{Guid.NewGuid()}",
            new UpdateTaskModel { Title = "Missing" }, Json);

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteTaskRemovesItFromDatabase()
    {
        var project = await fixture.AddProjectAsync("Delete task");
        var task = await fixture.AddTaskAsync(project.Id, "Temporary");

        using var deleted = await fixture.Client.DeleteAsync($"/api/tasks/{task.Id}");
        using var deletedAgain = await fixture.Client.DeleteAsync($"/api/tasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(await fixture.GetTaskRowAsync(task.Id));
        using var problem = await AssertProblemAsync(deletedAgain, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RemovingUserFromProjectUnassignsTheirTasks()
    {
        var (projectId, memberId) = await AddProjectWithMemberAsync();
        var task = await fixture.AddTaskAsync(projectId, "Inspect", memberId);

        using var response = await fixture.Client.DeleteAsync($"/api/projects/{projectId}/users/{memberId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(new TaskRow(projectId, "Inspect", null, "Todo", null, null), await fixture.GetTaskRowAsync(task.Id));
    }

    private async Task<(Guid ProjectId, Guid MemberId)> AddProjectWithMemberAsync()
    {
        var project = await fixture.AddProjectAsync("Task project");
        var user = await fixture.AddUserAsync("Member", $"task-{Guid.NewGuid():N}@example.com");
        await fixture.AddMemberAsync(project.Id, user.Id);
        return (project.Id, user.Id);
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
