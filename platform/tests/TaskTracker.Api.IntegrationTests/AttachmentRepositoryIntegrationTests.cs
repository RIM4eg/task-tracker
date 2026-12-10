using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Attachments;
using TaskTracker.Application.Tasks;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class AttachmentRepositoryIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task RepositoryPersistsAttachmentsInUploadOrder()
    {
        var taskId = await AddTaskAsync();
        var first = await fixture.AddAttachmentRowAsync(taskId, "first.pdf", 10);
        var second = await fixture.AddAttachmentRowAsync(taskId, "second.pdf");
        await using var scope = fixture.Services.CreateAsyncScope();

        var attachments = await scope.ServiceProvider.GetRequiredService<IAttachmentRepository>().ListByTaskAsync(taskId);

        Assert.Equal(new AttachmentRow(taskId, "first.pdf", "application/pdf", 10, true),
            await fixture.GetAttachmentRowAsync(first.Id));
        Assert.Equal([first.Id, second.Id], attachments.Select(attachment => attachment.Id));
    }

    [Fact]
    public async Task DatabaseRejectsBlankNamesAndEmptyFiles()
    {
        var taskId = await AddTaskAsync();
        var existing = await fixture.AddAttachmentRowAsync(taskId, "plan.pdf");

        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AddAttachmentRowAsync(taskId, "  "));
        await Assert.ThrowsAsync<DbUpdateException>(() => fixture.AddAttachmentRowAsync(taskId, "empty.pdf", sizeBytes: 0));
        Assert.Equal([existing.Id], await fixture.GetAttachmentIdsAsync(taskId));
    }

    [Fact]
    public async Task RepositoryHidesUnfinishedUploadsButListsTheirIdsForCleanup()
    {
        var project = await fixture.AddProjectAsync("Attachments");
        var task = await fixture.AddTaskAsync(project.Id, "Inspect");
        var uploading = await fixture.AddAttachmentRowAsync(task.Id, "plan.pdf", isUploaded: false);
        await using var scope = fixture.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAttachmentRepository>();

        Assert.False((await fixture.GetAttachmentRowAsync(uploading.Id))?.IsUploaded);
        Assert.Null(await repository.GetByIdAsync(uploading.Id));
        Assert.Empty(await repository.ListByTaskAsync(task.Id));
        Assert.Equal([uploading.Id], await repository.ListIdsByTasksAsync([task.Id]));
    }

    [Fact]
    public async Task RepositoryListsAndDeletesAttachmentsOfGivenTasks()
    {
        var firstTaskId = await AddTaskAsync();
        var secondTaskId = await AddTaskAsync();
        var otherTaskId = await AddTaskAsync();
        var first = await fixture.AddAttachmentRowAsync(firstTaskId, "first.pdf");
        var second = await fixture.AddAttachmentRowAsync(secondTaskId, "second.pdf");
        var other = await fixture.AddAttachmentRowAsync(otherTaskId, "other.pdf");
        await using var scope = fixture.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAttachmentRepository>();

        Assert.Equal(new[] { first.Id, second.Id }.Order(), (await repository.ListIdsByTasksAsync([firstTaskId, secondTaskId])).Order());
        await repository.DeleteByTasksAsync([firstTaskId, secondTaskId]);

        Assert.Empty(await fixture.GetAttachmentIdsAsync(firstTaskId));
        Assert.Empty(await fixture.GetAttachmentIdsAsync(secondTaskId));
        Assert.Equal([other.Id], await fixture.GetAttachmentIdsAsync(otherTaskId));
    }

    private async Task<Guid> AddTaskAsync()
    {
        var project = await fixture.AddProjectAsync("Attachments");
        return (await fixture.AddTaskAsync(project.Id, "Inspect")).Id;
    }
}
