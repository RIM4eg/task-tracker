using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Users;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class UserRepositoryIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task RepositoryPersistsAndRetrievesUsers()
    {
        var user = await fixture.AddUserAsync("Repository user", $"repository-{Guid.NewGuid():N}@example.com");
        await using var scope = fixture.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var persisted = await repository.GetByIdAsync(user.Id);

        Assert.NotNull(persisted);
        Assert.Equal(user.Email, persisted.Email);
        Assert.Equal(user.DisplayName, persisted.DisplayName);
    }

    [Fact]
    public async Task RepositoryEnforcesUniqueEmailConstraint()
    {
        var suffix = Guid.NewGuid().ToString("N");
        await fixture.AddUserAsync("First", $"duplicate-{suffix}@example.com");

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.AddUserAsync("Second", $"duplicate-{suffix}@example.com"));
        Assert.IsType<DbUpdateException>(exception.InnerException);
    }

    [Fact]
    public async Task RepositoryListsUserProjectsOrderedByName()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var user = await fixture.AddUserAsync("Member", $"projects-{suffix}@example.com");
        var tunnel = await fixture.AddProjectAsync("Tunnel " + suffix);
        var bridge = await fixture.AddProjectAsync("Bridge " + suffix);
        await fixture.AddProjectAsync("Other " + suffix);
        await fixture.AddMemberAsync(tunnel.Id, user.Id);
        await fixture.AddMemberAsync(bridge.Id, user.Id);
        Assert.Equal(new[] { tunnel.Id, bridge.Id }.Order(), await fixture.GetMembershipProjectIdsAsync(user.Id));

        await using var scope = fixture.Services.CreateAsyncScope();
        var projects = await scope.ServiceProvider.GetRequiredService<IUserRepository>().ListProjectsAsync(user.Id);

        Assert.Equal([bridge.Id, tunnel.Id], projects.Select(project => project.Id));
    }
}
