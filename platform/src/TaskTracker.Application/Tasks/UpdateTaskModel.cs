using System.ComponentModel.DataAnnotations;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

/// <summary>Replacement values for an existing task.</summary>
public sealed record UpdateTaskModel
{
    /// <summary>Task title. Leading and trailing whitespace is removed.</summary>
    [Required]
    [StringLength(200)]
    public string Title { get; init; } = string.Empty;

    /// <summary>Optional description, stored as sent. Omitting it clears the description.</summary>
    [StringLength(4000)]
    public string? Description { get; init; }

    /// <summary>New status of the task. Defaults to <c>Todo</c> when omitted.</summary>
    public ProjectTaskStatus Status { get; init; }

    /// <summary>Assignee of the task. The user must work in the project; omitting it unassigns the task.</summary>
    public Guid? AssigneeId { get; init; }

    /// <summary>Optional due date (<c>YYYY-MM-DD</c>). Omitting it clears the deadline.</summary>
    public DateOnly? Deadline { get; init; }
}
