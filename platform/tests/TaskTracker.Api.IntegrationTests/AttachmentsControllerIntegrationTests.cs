using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TaskTracker.Application.Attachments;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class AttachmentsControllerIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task UploadStoresFileInS3AndMetadataInDatabase()
    {
        var (_, taskId) = await AddTaskAsync();

        using var response = await UploadAsync(taskId, "bridge plan.pdf", "application/pdf", "drawing bytes"u8.ToArray());
        var attachment = await response.Content.ReadFromJsonAsync<AttachmentDto>();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/api/attachments/{attachment!.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(new AttachmentDto(attachment.Id, taskId, "bridge plan.pdf", "application/pdf", 13), attachment);
        Assert.Equal(new AttachmentRow(taskId, "bridge plan.pdf", "application/pdf", 13, true),
            await fixture.GetAttachmentRowAsync(attachment.Id));
        Assert.Equal("drawing bytes"u8.ToArray(), await fixture.GetStoredFileAsync(attachment.Id));
    }

    [Fact]
    public async Task UploadToUnknownTaskReturnsNotFound()
    {
        using var response = await UploadAsync(Guid.NewGuid(), "plan.pdf", "application/pdf", [1, 2, 3]);

        using var problem = await AssertProblemAsync(response, HttpStatusCode.NotFound);
        Assert.StartsWith("Task", problem.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task UploadRejectsMissingEmptyAndOversizedFiles()
    {
        var (_, taskId) = await AddTaskAsync();
        using var noFile = new MultipartFormDataContent { { new StringContent("x"), "other" } };

        using var missing = await fixture.Client.PostAsync($"/api/tasks/{taskId}/attachments", noFile);
        using var empty = await UploadAsync(taskId, "empty.pdf", "application/pdf", []);
        using var oversized = await UploadAsync(taskId, "huge.bin", "application/octet-stream", new byte[25 * 1024 * 1024 + 1]);

        using var missingProblem = await AssertProblemAsync(missing, HttpStatusCode.BadRequest);
        using var emptyProblem = await AssertProblemAsync(empty, HttpStatusCode.BadRequest);
        using var oversizedProblem = await AssertProblemAsync(oversized, HttpStatusCode.BadRequest);
        Assert.Empty(await fixture.GetAttachmentIdsAsync(taskId));
    }

    [Fact]
    public async Task DownloadReturnsStoredBytesWithOriginalNameAndType()
    {
        var (_, taskId) = await AddTaskAsync();
        using var upload = await UploadAsync(taskId, "креслення.pdf", "application/pdf", "drawing bytes"u8.ToArray());
        var attachment = await upload.Content.ReadFromJsonAsync<AttachmentDto>();

        using var response = await fixture.Client.GetAsync($"/api/attachments/{attachment!.Id}/content");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("креслення.pdf", response.Content.Headers.ContentDisposition?.FileNameStar);
        Assert.Equal("drawing bytes"u8.ToArray(), await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task ListAndGetReturnAttachmentMetadata()
    {
        var (_, taskId) = await AddTaskAsync();
        using var first = await UploadAsync(taskId, "first.pdf", "application/pdf", [1]);
        using var second = await UploadAsync(taskId, "second.png", "image/png", [1, 2]);
        var firstAttachment = await first.Content.ReadFromJsonAsync<AttachmentDto>();
        var secondAttachment = await second.Content.ReadFromJsonAsync<AttachmentDto>();

        var list = await fixture.Client.GetFromJsonAsync<AttachmentDto[]>($"/api/tasks/{taskId}/attachments");
        var single = await fixture.Client.GetFromJsonAsync<AttachmentDto>($"/api/attachments/{secondAttachment!.Id}");

        Assert.Equal([firstAttachment!, secondAttachment], list!);
        Assert.Equal(secondAttachment, single);
    }

    [Fact]
    public async Task UnknownAttachmentsAndTasksReturnNotFound()
    {
        using var list = await fixture.Client.GetAsync($"/api/tasks/{Guid.NewGuid()}/attachments");
        using var get = await fixture.Client.GetAsync($"/api/attachments/{Guid.NewGuid()}");
        using var download = await fixture.Client.GetAsync($"/api/attachments/{Guid.NewGuid()}/content");
        using var delete = await fixture.Client.DeleteAsync($"/api/attachments/{Guid.NewGuid()}");

        using var listProblem = await AssertProblemAsync(list, HttpStatusCode.NotFound);
        using var getProblem = await AssertProblemAsync(get, HttpStatusCode.NotFound);
        using var downloadProblem = await AssertProblemAsync(download, HttpStatusCode.NotFound);
        using var deleteProblem = await AssertProblemAsync(delete, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteRemovesMetadataAndFile()
    {
        var (_, taskId) = await AddTaskAsync();
        using var upload = await UploadAsync(taskId, "plan.pdf", "application/pdf", [1, 2, 3]);
        var attachment = await upload.Content.ReadFromJsonAsync<AttachmentDto>();

        using var deleted = await fixture.Client.DeleteAsync($"/api/attachments/{attachment!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(await fixture.GetAttachmentRowAsync(attachment.Id));
        Assert.Null(await fixture.GetStoredFileAsync(attachment.Id));
    }

    [Fact]
    public async Task DeletingTaskRemovesItsAttachmentsAndFiles()
    {
        var (projectId, taskId) = await AddTaskAsync();
        var otherTaskId = (await fixture.AddTaskAsync(projectId, "Survey")).Id;
        using var upload = await UploadAsync(taskId, "plan.pdf", "application/pdf", [1, 2, 3]);
        using var otherUpload = await UploadAsync(otherTaskId, "other.pdf", "application/pdf", [4]);
        var attachment = await upload.Content.ReadFromJsonAsync<AttachmentDto>();
        var otherAttachment = await otherUpload.Content.ReadFromJsonAsync<AttachmentDto>();

        using var deleted = await fixture.Client.DeleteAsync($"/api/tasks/{taskId}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(await fixture.GetAttachmentRowAsync(attachment!.Id));
        Assert.Null(await fixture.GetStoredFileAsync(attachment.Id));
        Assert.Equal([4], await fixture.GetStoredFileAsync(otherAttachment!.Id));
    }

    [Fact]
    public async Task DeletingProjectRemovesItsAttachmentsAndFiles()
    {
        var (projectId, taskId) = await AddTaskAsync();
        var (_, otherTaskId) = await AddTaskAsync();
        using var upload = await UploadAsync(taskId, "plan.pdf", "application/pdf", [1, 2, 3]);
        using var otherUpload = await UploadAsync(otherTaskId, "other.pdf", "application/pdf", [4]);
        var attachment = await upload.Content.ReadFromJsonAsync<AttachmentDto>();
        var otherAttachment = await otherUpload.Content.ReadFromJsonAsync<AttachmentDto>();

        using var deleted = await fixture.Client.DeleteAsync($"/api/projects/{projectId}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Null(await fixture.GetAttachmentRowAsync(attachment!.Id));
        Assert.Null(await fixture.GetStoredFileAsync(attachment.Id));
        Assert.Equal([4], await fixture.GetStoredFileAsync(otherAttachment!.Id));
    }

    private async Task<(Guid ProjectId, Guid TaskId)> AddTaskAsync()
    {
        var project = await fixture.AddProjectAsync("Attachments");
        var task = await fixture.AddTaskAsync(project.Id, "Inspect");
        return (project.Id, task.Id);
    }

    private Task<HttpResponseMessage> UploadAsync(Guid taskId, string fileName, string contentType, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        var form = new MultipartFormDataContent { { file, "file", fileName } };
        return fixture.Client.PostAsync($"/api/tasks/{taskId}/attachments", form);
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
