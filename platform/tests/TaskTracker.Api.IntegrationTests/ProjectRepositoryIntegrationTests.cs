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
            await repository.UpdateAsync(tracked);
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
}
