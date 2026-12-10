using Riok.Mapperly.Abstractions;
using TaskTracker.Domain.Attachments;

namespace TaskTracker.Application.Attachments;

[Mapper]
public partial class AttachmentMapper
{
    [MapperIgnoreTarget(nameof(Attachment.Id))]
    [MapperIgnoreTarget(nameof(Attachment.IsUploaded))]
    [MapperIgnoreSource(nameof(UploadAttachmentModel.Content))]
    public partial Attachment ToEntity(UploadAttachmentModel model, Guid taskId);

    [MapperIgnoreSource(nameof(Attachment.IsUploaded))]
    public partial AttachmentDto ToDto(Attachment attachment);
}
