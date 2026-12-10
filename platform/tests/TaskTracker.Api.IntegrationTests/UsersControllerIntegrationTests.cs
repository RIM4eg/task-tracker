using TaskTracker.Application.Projects;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskTracker.Application.Users;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class UsersControllerIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task ListUsersReturnsUsersInDisplayNameOrder()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var zulu = await fixture.AddUserAsync("Zulu " + suffix, $"zulu-{suffix}@example.com");
        var alpha = await fixture.AddUserAsync("Alpha " + suffix, $"alpha-{suffix}@example.com");

        var response = await fixture.Client.GetFromJsonAsync<UserDto[]>("/api/users");

        Assert.NotNull(response);
        var alphaIndex = Array.FindIndex(response, user => user.Id == alpha.Id);
        var zuluIndex = Array.FindIndex(response, user => user.Id == zulu.Id);
        Assert.True(alphaIndex >= 0 && zuluIndex > alphaIndex);
    }

    [Fact]
    public async Task GetUserReturnsPersistedUser()
    {
        var user = await fixture.AddUserAsync("Ada Lovelace", $"ada-{Guid.NewGuid():N}@example.com");

        var response = await fixture.Client.GetFromJsonAsync<UserDto>($"/api/users/{user.Id}");

        Assert.NotNull(response);
        Assert.Equal(user.Id, response.Id);
        Assert.Equal(user.DisplayName, response.DisplayName);
        Assert.Equal(user.Email, response.Email);
        Assert.InRange((user.CreatedAtUtc - response.CreatedAtUtc).Duration(), TimeSpan.Zero, TimeSpan.FromMicroseconds(1));
    }

    [Fact]
    public async Task GetUnknownUserReturnsProblemDetailsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/users/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal(404, body.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task CreateUserReturnsCreatedResourceAndCanBeRetrieved()
    {
        var request = new CreateUserModel
        {
            DisplayName = "Ada Lovelace",
            Email = $"ADA-{Guid.NewGuid():N}@EXAMPLE.COM"
        };

        using var response = await fixture.Client.PostAsJsonAsync("/api/users", request);
        var user = await response.Content.ReadFromJsonAsync<UserDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(user);
        Assert.Equal($"/api/users/{user.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(request.DisplayName, user.DisplayName);
        Assert.Equal(request.Email.ToLowerInvariant(), user.Email);

        var persisted = await fixture.Client.GetFromJsonAsync<UserDto>(response.Headers.Location);
        Assert.Equal(user.Id, persisted?.Id);
    }

    [Fact]
    public async Task CreateUserReturnsConflictWhenEmailAlreadyExistsIgnoringCase()
    {
        var email = $"duplicate-{Guid.NewGuid():N}@example.com";
        await fixture.AddUserAsync("Existing user", email);

        using var response = await fixture.Client.PostAsJsonAsync("/api/users", new CreateUserModel
        {
            DisplayName = "Duplicate user",
            Email = email.ToUpperInvariant()
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("Conflict", problem.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task CreateUserTrimsEmailBeforeCheckingForDuplicates()
    {
        var email = $"padded-{Guid.NewGuid():N}@example.com";
        await fixture.AddUserAsync("Existing user", email);

        using var response = await fixture.Client.PostAsJsonAsync("/api/users", new CreateUserModel
        {
            DisplayName = "Padded duplicate",
            Email = $"  {email.ToUpperInvariant()}  "
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateUserValidatesEmailAndDisplayName()
    {
        using var response = await fixture.Client.PostAsJsonAsync("/api/users", new CreateUserModel
        {
            DisplayName = "",
            Email = "not-an-email"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ListUserProjectsReturnsProjectsTheUserWorksIn()
    {
        var user = await fixture.AddUserAsync("Member", $"member-{Guid.NewGuid():N}@example.com");
        var project = await fixture.AddProjectAsync("Bridge");
        await fixture.AddProjectAsync("Not joined");
        await fixture.AddMemberAsync(project.Id, user.Id);
        Assert.Equal([project.Id], await fixture.GetMembershipProjectIdsAsync(user.Id));

        var projects = await fixture.Client.GetFromJsonAsync<ProjectDto[]>($"/api/users/{user.Id}/projects");

        Assert.Equal(project.Id, Assert.Single(projects!).Id);
    }

    [Fact]
    public async Task ListProjectsOfUnknownUserReturnsNotFound()
    {
        using var response = await fixture.Client.GetAsync($"/api/users/{Guid.NewGuid()}/projects");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
