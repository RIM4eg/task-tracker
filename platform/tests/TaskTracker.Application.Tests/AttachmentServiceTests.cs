using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using TaskTracker.Application.Attachments;
using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Tasks;
using TaskTracker.Domain.Tasks;
using Xunit;

namespace TaskTracker.Application.Tests;

public sealed class AttachmentServiceTests
{
    private readonly ProjectTask _task = new() { ProjectId = Guid.NewGuid(), Title = "Inspect" };
    private readonly InMemoryAttachmentRepository _attachments = new();
    private readonly InMemoryFileStorage _storage = new();

    [Fact]
    public async Task UploadStoresFileUnderAttachmentIdAndSavesMetadata()
    {
        var result = await CreateService().UploadAsync(_task.Id, Upload("plan.pdf", "drawing"));

        var saved = Assert.Single(_attachments.Attachments);
        Assert.Equal(new AttachmentDto(saved.Id, _task.Id, "plan.pdf", "application/pdf", 7), result);
        Assert.True(saved.IsUploaded);
        Assert.Equal("drawing", Encoding.UTF8.GetString(_storage.Files[saved.Id]));
    }

    [Fact]
    public async Task UploadThrowsWhenTaskDoesNotExistAndStoresNothing()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().UploadAsync(Guid.NewGuid(), Upload("plan.pdf", "x")));

        Assert.Empty(_storage.Files);
        Assert.Empty(_attachments.Attachments);
    }

    [Fact]
    public async Task UploadRemovesRowWhenStorageFails()
    {
        var service = CreateService(new InMemoryFileStorage { FailUploads = true });

        await Assert.ThrowsAsync<IOException>(() => service.UploadAsync(_task.Id, Upload("plan.pdf", "x")));
        Assert.Empty(_attachments.Attachments);
    }

    [Fact]
    public async Task UploadRethrowsOriginalErrorAndKeepsHiddenRowWhenCleanupFails()
    {
        var service = CreateService(new InMemoryFileStorage { FailUploads = true, FailDeletes = true });

        await Assert.ThrowsAsync<IOException>(() => service.UploadAsync(_task.Id, Upload("plan.pdf", "x")));
        var leftover = Assert.Single(_attachments.Attachments);
        Assert.False(leftover.IsUploaded);
        Assert.Empty(await service.ListByTaskAsync(_task.Id));
    }

    [Fact]
    public async Task UploadStoresNothingWhenRowCannotBeAdded()
    {
        _attachments.FailAdds = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().UploadAsync(_task.Id, Upload("plan.pdf", "x")));
        Assert.Empty(_storage.Files);
    }

    [Fact]
    public async Task UploadRemovesFileAndRowWhenMarkingUploadedFails()
    {
        _attachments.FailSaves = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService().UploadAsync(_task.Id, Upload("plan.pdf", "x")));
        Assert.Empty(_storage.Files);
        Assert.Empty(_attachments.Attachments);
    }

    [Fact]
    public async Task UnfinishedUploadIsHidden()
    {
        var attachment = _attachments.Add(_task.Id, isUploaded: false);
        var service = CreateService();

        Assert.Empty(await service.ListByTaskAsync(_task.Id));
        Assert.Null(await service.GetByIdAsync(attachment.Id));
        Assert.Null(await service.OpenContentAsync(attachment.Id));
        Assert.False(await service.DeleteAsync(attachment.Id));
        Assert.Single(_attachments.Attachments);
    }

    [Fact]
    public async Task OpenContentReturnsMetadataAndStoredBytes()
    {
        var uploaded = await CreateService().UploadAsync(_task.Id, Upload("plan.pdf", "drawing"));

        var file = await CreateService().OpenContentAsync(uploaded.Id);

        Assert.NotNull(file);
        Assert.Equal(uploaded, file.Attachment);
        using var reader = new StreamReader(file.Content);
        Assert.Equal("drawing", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task OpenContentAndGetReturnNullForUnknownAttachment()
    {
        Assert.Null(await CreateService().OpenContentAsync(Guid.NewGuid()));
        Assert.Null(await CreateService().GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ListByTaskThrowsWhenTaskDoesNotExist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().ListByTaskAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task DeleteRemovesMetadataAndFile()
    {
        var uploaded = await CreateService().UploadAsync(_task.Id, Upload("plan.pdf", "drawing"));
        var service = CreateService();

        Assert.True(await service.DeleteAsync(uploaded.Id));
        Assert.False(await service.DeleteAsync(uploaded.Id));
        Assert.Empty(_attachments.Attachments);
        Assert.Empty(_storage.Files);
    }

    [Fact]
    public async Task DeleteByTasksRemovesOnlyThoseTasksRowsAndFiles()
    {
        var secondTaskId = Guid.NewGuid();
        var first = _attachments.Add(_task.Id);
        var unfinished = _attachments.Add(_task.Id, isUploaded: false);
        var second = _attachments.Add(secondTaskId);
        var other = _attachments.Add(Guid.NewGuid());
        foreach (var attachment in _attachments.Attachments)
        {
            _storage.Files[attachment.Id] = [1];
        }

        await CreateService().DeleteByTasksAsync([_task.Id, secondTaskId]);

        Assert.Equal([other.Id], _attachments.Attachments.Select(attachment => attachment.Id));
        Assert.Equal([other.Id], _storage.Files.Keys);
    }

    private AttachmentService CreateService(IFileStorage? storage = null) =>
        new(_attachments, new TaskLookup(_task), storage ?? _storage, new AttachmentMapper(),
            NullLogger<AttachmentService>.Instance);

    private static UploadAttachmentModel Upload(string fileName, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        return new UploadAttachmentModel(fileName, "application/pdf", bytes.Length, new MemoryStream(bytes));
    }

    private sealed class TaskLookup(ProjectTask task) : ITaskRepository
    {
        public Task<ProjectTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(task.Id == id ? task : null);

        public Task<IReadOnlyList<ProjectTask>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AddAsync(ProjectTask task, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
