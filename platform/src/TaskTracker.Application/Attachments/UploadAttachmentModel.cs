namespace TaskTracker.Application.Attachments;

public sealed record UploadAttachmentModel(string FileName, string ContentType, long SizeBytes, Stream Content);
