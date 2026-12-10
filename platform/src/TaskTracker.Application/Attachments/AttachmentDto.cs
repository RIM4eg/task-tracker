namespace TaskTracker.Application.Attachments;

/// <summary>Metadata of a file attached to a task. Download the file from <c>GET /api/attachments/{id}/content</c>.</summary>
/// <param name="Id">Attachment identifier.</param>
/// <param name="TaskId">Identifier of the task the file is attached to.</param>
/// <param name="FileName">Original file name.</param>
/// <param name="ContentType">Media type of the file, for example <c>application/pdf</c>.</param>
/// <param name="SizeBytes">File size in bytes.</param>
public sealed record AttachmentDto(Guid Id, Guid TaskId, string FileName, string ContentType, long SizeBytes);
