using Riok.Mapperly.Abstractions;
using TaskTracker.Domain.Comments;

namespace TaskTracker.Application.Comments;

[Mapper]
public partial class CommentMapper
{
    [MapperIgnoreTarget(nameof(Comment.Id))]
    public partial Comment ToEntity(CreateCommentModel model, Guid taskId);

    public partial CommentDto ToDto(Comment comment);
}
