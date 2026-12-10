using TaskTracker.Application.Users;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskTracker.Application.Projects;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class ProjectsControllerIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task ListProjectsReturnsProjectsInNameOrder()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var zulu = await fixture.AddProjectAsync("Zulu " + suffix);
        var alpha = await fixture.AddProjectAsync("Alpha " + suffix);

        var response = await fixture.Client.GetFromJsonAsync<ProjectDto[]>("/api/projects");

        Assert.NotNull(response);
        var alphaIndex = Array.FindIndex(response, project => project.Id == alpha.Id);
        var zuluIndex = Array.FindIndex(response, project => project.Id == zulu.Id);
        Assert.True(alphaIndex >= 0 && zuluIndex > alphaIndex);
    }

    [Fact]
    public async Task GetProjectReturnsPersistedProject()
    {
        var project = await fixture.AddProjectAsync("Bridge", "Steel arch bridge");

        var response = await fixture.Client.GetFromJsonAsync<ProjectDto>($"/api/projects/{project.Id}");

        Assert.NotNull(response);
        Assert.Equal(project.Id, response.Id);
        Assert.Equal(project.Name, response.Name);
        Assert.Equal(project.Description, response.Description);
    }

    [Fact]
    public async Task GetUnknownProjectReturnsProblemDetailsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/projects/{Guid.NewGuid()}");

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateProjectReturnsCreatedResourceAndCanBeRetrieved()
    {
        using var response = await fixture.Client.PostAsJsonAsync("/api/projects", new CreateProjectModel
        {
            Name = "  Tunnel  ",
            Description = "Twin-bore tunnel"
        });
        var project = await response.Content.ReadFromJsonAsync<ProjectDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(project);
        Assert.Equal($"/api/projects/{project.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Tunnel", project.Name);
        Assert.Equal("Twin-bore tunnel", project.Description);

        var persisted = await fixture.Client.GetFromJsonAsync<ProjectDto>(response.Headers.Location);
        Assert.Equal(project.Id, persisted?.Id);
    }

    [Fact]
    public async Task CreateProjectValidatesName()
    {
        using var response = await fixture.Client.PostAsJsonAsync("/api/projects", new CreateProjectModel
        {
            Name = " ",
            Description = new string('x', 2001)
        });

        using var body = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        var errors = body.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("Name", out _));
        Assert.True(errors.TryGetProperty("Description", out _));
    }

    [Fact]
    public async Task UpdateProjectReplacesValues()
    {
        var project = await fixture.AddProjectAsync("Before", "Old description");

        using var response = await fixture.Client.PutAsJsonAsync($"/api/projects/{project.Id}", new UpdateProjectModel
        {
            Name = "After"
        });
        var updated = await response.Content.ReadFromJsonAsync<ProjectDto>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(updated);
        Assert.Equal("After", updated.Name);
        Assert.Null(updated.Description);

        var persisted = await fixture.Client.GetFromJsonAsync<ProjectDto>($"/api/projects/{project.Id}");
        Assert.Equal("After", persisted?.Name);
    }

    [Fact]
    public async Task UpdateUnknownProjectReturnsNotFound()
    {
        using var response = await fixture.Client.PutAsJsonAsync(
            $"/api/projects/{Guid.NewGuid()}",
            new UpdateProjectModel { Name = "Missing" });

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteProjectRemovesItAndThenReturnsNotFound()
    {
        var project = await fixture.AddProjectAsync("To delete");

        using var deleted = await fixture.Client.DeleteAsync($"/api/projects/{project.Id}");
        using var deletedAgain = await fixture.Client.DeleteAsync($"/api/projects/{project.Id}");
        using var lookup = await fixture.Client.GetAsync($"/api/projects/{project.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var problem = await AssertProblemAsync(deletedAgain, HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, lookup.StatusCode);
    }

    private static async Task<JsonDocument> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal((int)expectedStatus, body.RootElement.GetProperty("status").GetInt32());
        return body;
    }

    [Fact]
    public async Task AddUserSavesMembershipToDatabase()
    {
        var project = await fixture.AddProjectAsync("Add member");
        var user = await fixture.AddUserAsync("Ada Lovelace", $"ada-{Guid.NewGuid():N}@example.com");
        var url = $"/api/projects/{project.Id}/users";

        using var added = await fixture.Client.PutAsync($"{url}/{user.Id}", null);
        using var addedAgain = await fixture.Client.PutAsync($"{url}/{user.Id}", null);

        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, addedAgain.StatusCode);
        Assert.Equal([user.Id], await fixture.GetMembershipUserIdsAsync(project.Id));
        var users = await fixture.Client.GetFromJsonAsync<UserDto[]>(url);
        Assert.Equal(user.Id, Assert.Single(users!).Id);
    }

    [Fact]
    public async Task RemoveUserDeletesMembershipFromDatabase()
    {
        var project = await fixture.AddProjectAsync("Remove member");
        var user = await fixture.AddUserAsync("Grace Hopper", $"grace-{Guid.NewGuid():N}@example.com");
        await fixture.AddMemberAsync(project.Id, user.Id);
        var url = $"/api/projects/{project.Id}/users";

        using var removed = await fixture.Client.DeleteAsync($"{url}/{user.Id}");

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Empty(await fixture.GetMembershipUserIdsAsync(project.Id));
        Assert.Empty((await fixture.Client.GetFromJsonAsync<UserDto[]>(url))!);
    }

    [Fact]
    public async Task ListUsersOfUnknownProjectReturnsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/projects/{Guid.NewGuid()}/users");

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.StartsWith("Project", problem.RootElement.GetProperty("detail").GetString());
        Assert.Equal("Not Found", problem.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task AddUnknownUserReturnsNotFound()
    {
        var project = await fixture.AddProjectAsync("Unknown user");

        using var response = await fixture.Client.PutAsync($"/api/projects/{project.Id}/users/{Guid.NewGuid()}", null);

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.StartsWith("User", problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task RemoveNonMemberReturnsNotFound()
    {
        var project = await fixture.AddProjectAsync("Non-member");
        var user = await fixture.AddUserAsync("Outsider", $"outsider-{Guid.NewGuid():N}@example.com");

        using var response = await fixture.Client.DeleteAsync($"/api/projects/{project.Id}/users/{user.Id}");

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
    }
}
