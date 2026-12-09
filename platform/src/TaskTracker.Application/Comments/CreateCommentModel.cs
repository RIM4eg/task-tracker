using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Comments;

/// <summary>Values for a new comment.</summary>
public sealed record CreateCommentModel
{
    /// <summary>Identifier of the user writing the comment.</summary>
    public required Guid AuthorId { get; init; }

    /// <summary>Comment text, stored as sent. It must contain more than whitespace.</summary>
    [Required]
    [StringLength(4000)]
    public string Body { get; init; } = string.Empty;
}
