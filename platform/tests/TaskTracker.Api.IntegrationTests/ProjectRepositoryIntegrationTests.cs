using TaskTracker.Application.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Projects;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class ProjectRepositoryIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task RepositoryPersistsAndRetrievesProjects()
    {
        var project = await fixture.AddProjectAsync("Repository project", "Stored description");
        await using var scope = fixture.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProjectRepository>();

        var persisted = await repository.GetByIdAsync(project.Id);

        Assert.NotNull(persisted);
        Assert.Equal(project.Name, persisted.Name);
        Assert.Equal(project.Description, persisted.Description);
    }

    [Fact]
    public async Task RepositoryUpdatesProjects()
    {
        var project = await fixture.AddProjectAsync("Before update");
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
            var tracked = await repository.GetByIdAsync(project.Id);
            Assert.NotNull(tracked);
            tracked.Name = "After update";
            tracked.Description = "Updated description";
            await repository.SaveChangesAsync();
        }

        await using var readScope = fixture.Services.CreateAsyncScope();
        var persisted = await readScope.ServiceProvider.GetRequiredService<IProjectRepository>().GetByIdAsync(project.Id);

        Assert.NotNull(persisted);
        Assert.Equal("After update", persisted.Name);
        Assert.Equal("Updated description", persisted.Description);
    }

    [Fact]
    public async Task RepositoryDeletesProjectsAndReportsMissingOnes()
    {
        var project = await fixture.AddProjectAsync("To delete");
        await using var scope = fixture.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IProjectRepository>();

        Assert.True(await repository.DeleteAsync(project.Id));
        Assert.False(await repository.DeleteAsync(project.Id));
        Assert.Null(await repository.GetByIdAsync(project.Id));
    }

    [Fact]
    public async Task DatabaseRejectsBlankProjectNames()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AddProjectAsync("   "));
    }

    [Fact]
    public async Task SavingProjectUsersPersistsMembershipsLoadedInDisplayNameOrder()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var project = await fixture.AddProjectAsync("Members " + suffix);
        var zulu = await fixture.AddUserAsync("Zulu", $"zulu-{suffix}@example.com");
        var alpha = await fixture.AddUserAsync("Alpha", $"alpha-{suffix}@example.com");
        await fixture.AddUserAsync("Outsider", $"outsider-{suffix}@example.com");
        await fixture.AddMemberAsync(project.Id, zulu.Id);
        await fixture.AddMemberAsync(project.Id, alpha.Id);

        await using var scope = fixture.Services.CreateAsyncScope();
        var loaded = await scope.ServiceProvider.GetRequiredService<IProjectRepository>().GetWithUsersAsync(project.Id);

        Assert.NotNull(loaded);
        Assert.Equal([alpha.Id, zulu.Id], loaded.Users.Select(user => user.Id));
        Assert.Equal(new[] { alpha.Id, zulu.Id }.Order(), await fixture.GetMembershipUserIdsAsync(project.Id));
    }

    [Fact]
    public async Task RemovingUserFromProjectDeletesMembershipOnly()
    {
        var project = await fixture.AddProjectAsync("Remove member");
        var user = await fixture.AddUserAsync("Member", $"member-{Guid.NewGuid():N}@example.com");
        await fixture.AddMemberAsync(project.Id, user.Id);
        Assert.Equal([user.Id], await fixture.GetMembershipUserIdsAsync(project.Id));
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
            var tracked = await repository.GetWithUsersAsync(project.Id);
            tracked!.Users.Clear();
            await repository.SaveChangesAsync();
        }

        await using var readScope = fixture.Services.CreateAsyncScope();
        var loaded = await readScope.ServiceProvider.GetRequiredService<IProjectRepository>().GetWithUsersAsync(project.Id);
        var stillExists = await readScope.ServiceProvider.GetRequiredService<IUserRepository>().GetByIdAsync(user.Id);

        Assert.Empty(loaded!.Users);
        Assert.Empty(await fixture.GetMembershipUserIdsAsync(project.Id));
        Assert.NotNull(stillExists);
    }

    [Fact]
    public async Task DeletingProjectRemovesItsMemberships()
    {
        var project = await fixture.AddProjectAsync("Cascade");
        var user = await fixture.AddUserAsync("Member", $"cascade-{Guid.NewGuid():N}@example.com");
        await fixture.AddMemberAsync(project.Id, user.Id);
        await using var scope = fixture.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IProjectRepository>().DeleteAsync(project.Id);

        Assert.Empty(await fixture.GetMembershipUserIdsAsync(project.Id));
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<IUserRepository>().ListProjectsAsync(user.Id));
    }
}
