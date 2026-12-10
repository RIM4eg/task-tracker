using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class TaskRepositoryIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task RepositoryPersistsAndRetrievesTasks()
    {
        var project = await fixture.AddProjectAsync("Tasks");
        var user = await fixture.AddUserAsync("Member", $"task-member-{Guid.NewGuid():N}@example.com");
        await fixture.AddMemberAsync(project.Id, user.Id);

        var task = await fixture.AddTaskAsync(project.Id, "Pour foundation", user.Id, new DateOnly(2027, 3, 1),
            ProjectTaskStatus.InProgress);

        Assert.Equal(new TaskRow(project.Id, "Pour foundation", null, "InProgress", user.Id, new DateOnly(2027, 3, 1)),
            await fixture.GetTaskRowAsync(task.Id));
        await using var scope = fixture.Services.CreateAsyncScope();
        var persisted = await scope.ServiceProvider.GetRequiredService<ITaskRepository>().GetByIdAsync(task.Id);
        Assert.NotNull(persisted);
        Assert.Equal(ProjectTaskStatus.InProgress, persisted.Status);
        Assert.Equal(user.Id, persisted.AssigneeId);
        Assert.Equal(new DateOnly(2027, 3, 1), persisted.Deadline);
    }

    [Fact]
    public async Task RepositoryUpdatesTasks()
    {
        var project = await fixture.AddProjectAsync("Update tasks");
        var task = await fixture.AddTaskAsync(project.Id, "Before");
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ITaskRepository>();
            var tracked = await repository.GetByIdAsync(task.Id);
            tracked!.Title = "After";
            tracked.Status = ProjectTaskStatus.Done;
            await repository.SaveChangesAsync();
        }

        var row = await fixture.GetTaskRowAsync(task.Id);

        Assert.Equal("After", row!.Title);
        Assert.Equal("Done", row.Status);
    }

    [Fact]
    public async Task ListByProjectOrdersByDeadlineThenTitleAndSkipsOtherProjects()
    {
        var project = await fixture.AddProjectAsync("Ordered tasks");
        var other = await fixture.AddProjectAsync("Other tasks");
        var noDeadline = await fixture.AddTaskAsync(project.Id, "A without deadline");
        var later = await fixture.AddTaskAsync(project.Id, "B later", deadline: new DateOnly(2027, 6, 1));
        var soonerZ = await fixture.AddTaskAsync(project.Id, "Z sooner", deadline: new DateOnly(2027, 1, 1));
        var soonerA = await fixture.AddTaskAsync(project.Id, "A sooner", deadline: new DateOnly(2027, 1, 1));
        await fixture.AddTaskAsync(other.Id, "Elsewhere");
        await using var scope = fixture.Services.CreateAsyncScope();

        var tasks = await scope.ServiceProvider.GetRequiredService<ITaskRepository>().ListByProjectAsync(project.Id);

        Assert.Equal([soonerA.Id, soonerZ.Id, later.Id, noDeadline.Id], tasks.Select(task => task.Id));
    }

    [Fact]
    public async Task DatabaseRejectsAssigneeWhoDoesNotWorkInProject()
    {
        var project = await fixture.AddProjectAsync("Strangers");
        var stranger = await fixture.AddUserAsync("Stranger", $"stranger-{Guid.NewGuid():N}@example.com");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AddTaskAsync(project.Id, "Inspect", stranger.Id));
        Assert.Empty(await fixture.GetTaskIdsAsync(project.Id));
    }

    [Fact]
    public async Task DatabaseRejectsBlankTitles()
    {
        var project = await fixture.AddProjectAsync("Blank titles");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AddTaskAsync(project.Id, "   "));
    }

    [Fact]
    public async Task RemovingUserFromProjectUnassignsTheirTasks()
    {
        var project = await fixture.AddProjectAsync("Unassign");
        var user = await fixture.AddUserAsync("Leaver", $"leaver-{Guid.NewGuid():N}@example.com");
        await fixture.AddMemberAsync(project.Id, user.Id);
        var task = await fixture.AddTaskAsync(project.Id, "Inspect", user.Id);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var projects = scope.ServiceProvider.GetRequiredService<IProjectRepository>();
            var tracked = await projects.GetWithUsersAsync(project.Id);
            tracked!.Users.Clear();
            await projects.SaveChangesAsync();
        }

        var row = await fixture.GetTaskRowAsync(task.Id);

        Assert.NotNull(row);
        Assert.Null(row.AssigneeId);
    }

    [Fact]
    public async Task DeletingProjectDeletesItsTasks()
    {
        var project = await fixture.AddProjectAsync("Cascade tasks");
        var user = await fixture.AddUserAsync("Member", $"cascade-task-{Guid.NewGuid():N}@example.com");
        await fixture.AddMemberAsync(project.Id, user.Id);
        var task = await fixture.AddTaskAsync(project.Id, "Inspect", user.Id);
        await using var scope = fixture.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<IProjectRepository>().DeleteAsync(project.Id);

        Assert.Null(await fixture.GetTaskRowAsync(task.Id));
    }

    [Fact]
    public async Task DeleteByProjectDeletesOnlyThatProjectsTasks()
    {
        var project = await fixture.AddProjectAsync("Delete tasks");
        var other = await fixture.AddProjectAsync("Keep tasks");
        await fixture.AddTaskAsync(project.Id, "Survey");
        await fixture.AddTaskAsync(project.Id, "Inspect");
        var kept = await fixture.AddTaskAsync(other.Id, "Keep");
        await using var scope = fixture.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<ITaskRepository>().DeleteByProjectAsync(project.Id);

        Assert.Empty(await fixture.GetTaskIdsAsync(project.Id));
        Assert.Equal([kept.Id], await fixture.GetTaskIdsAsync(other.Id));
    }
}
