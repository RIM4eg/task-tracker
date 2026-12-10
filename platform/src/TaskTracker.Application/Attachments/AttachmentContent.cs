namespace TaskTracker.Application.Attachments;

public sealed record AttachmentContent(AttachmentDto Attachment, Stream Content);
