using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Attachments;

namespace TaskTracker.Api.Controllers;

/// <summary>Provides endpoints for files attached to tasks.</summary>
/// <param name="attachmentService">Application service used to store and read attachments.</param>
[ApiController]
[Route("api")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
public sealed class AttachmentsController(IAttachmentService attachmentService) : ControllerBase
{
    private const long MaxFileBytes = 25 * 1024 * 1024;

    /// <summary>Lists files attached to a task.</summary>
    /// <remarks>Returns the task's attachments in upload order.</remarks>
    /// <param name="taskId">Task identifier.</param>
    [HttpGet("tasks/{taskId:guid}/attachments", Name = "ListTaskAttachments")]
    [ProducesResponseType(typeof(IReadOnlyList<AttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<IReadOnlyList<AttachmentDto>>> ListByTask(
        Guid taskId,
        CancellationToken cancellationToken)
    {
        var attachments = await attachmentService.ListByTaskAsync(taskId, cancellationToken);
        return Ok(attachments);
    }

    /// <summary>Uploads a file to a task.</summary>
    /// <remarks>
    /// Send the file as <c>multipart/form-data</c> in a part named <c>file</c>, up to 25 MB. Returns the stored file's
    /// metadata and its URL in the <c>Location</c> header.
    /// </remarks>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="file">The file to attach.</param>
    /// <response code="201">The file was stored.</response>
    /// <response code="400">The file is missing, empty, too large, or its name is longer than 255 characters.</response>
    /// <response code="404">The task does not exist.</response>
    [HttpPost("tasks/{taskId:guid}/attachments", Name = "UploadTaskAttachment")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxFileBytes + 64 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxFileBytes)]
    [ProducesResponseType(typeof(AttachmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AttachmentDto>> Upload(
        Guid taskId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var fileName = Path.GetFileName(file.FileName);
        if (file.Length == 0)
        {
            ModelState.AddModelError(nameof(file), "The file is empty.");
        }

        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255)
        {
            ModelState.AddModelError(nameof(file), "The file name must be 1 to 255 characters long.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem();
        }

        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        await using var content = file.OpenReadStream();
        var attachment = await attachmentService.UploadAsync(taskId,
            new UploadAttachmentModel(fileName, contentType, file.Length, content), cancellationToken);
        return CreatedAtRoute("GetAttachmentById", new { id = attachment.Id }, attachment);
    }

    /// <summary>Gets attachment metadata by ID.</summary>
    /// <remarks>Returns the file's name, media type and size. Download the file itself from <c>GET /api/attachments/{id}/content</c>.</remarks>
    /// <param name="id">Attachment identifier.</param>
    [HttpGet("attachments/{id:guid}", Name = "GetAttachmentById")]
    [ProducesResponseType(typeof(AttachmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<AttachmentDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var attachment = await attachmentService.GetByIdAsync(id, cancellationToken);
        return attachment is null ? NotFound() : Ok(attachment);
    }

    /// <summary>Downloads an attached file.</summary>
    /// <remarks>
    /// Returns the file with its stored media type and a <c>Content-Disposition</c> header carrying the original
    /// file name. Use this URL directly as a link or <c>href</c> to download the file in the browser.
    /// </remarks>
    /// <param name="id">Attachment identifier.</param>
    [HttpGet("attachments/{id:guid}/content", Name = "DownloadAttachment")]
    [ProducesResponseType(typeof(Stream), StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await attachmentService.OpenContentAsync(id, cancellationToken);
        return file is null
            ? NotFound()
            : File(file.Content, file.Attachment.ContentType, file.Attachment.FileName);
    }

    /// <summary>Deletes an attachment and its file.</summary>
    /// <remarks>Removes the attachment's metadata and its stored file.</remarks>
    /// <param name="id">Attachment identifier.</param>
    [HttpDelete("attachments/{id:guid}", Name = "DeleteAttachment")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await attachmentService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
