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

    [Fact]
    public async Task OpenApiDescribesProjectOperationsWithStableOperationIds()
    {
        using var response = await fixture.Client.GetAsync("/openapi/v1.json");
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var paths = document.RootElement.GetProperty("paths");
        var collection = paths.GetProperty("/api/projects");
        var item = paths.GetProperty("/api/projects/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("ListProjects", collection.GetProperty("get").GetProperty("operationId").GetString());
        Assert.Equal("CreateProject", collection.GetProperty("post").GetProperty("operationId").GetString());
        Assert.Equal("GetProjectById", item.GetProperty("get").GetProperty("operationId").GetString());
        Assert.Equal("UpdateProject", item.GetProperty("put").GetProperty("operationId").GetString());
        Assert.Equal("DeleteProject", item.GetProperty("delete").GetProperty("operationId").GetString());
    }

    private static async Task<JsonDocument> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal((int)expectedStatus, body.RootElement.GetProperty("status").GetInt32());
        return body;
    }
}
