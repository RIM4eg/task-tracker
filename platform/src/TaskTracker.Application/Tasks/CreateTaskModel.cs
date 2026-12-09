using System.ComponentModel.DataAnnotations;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

/// <summary>Values for a new task.</summary>
public sealed record CreateTaskModel
{
    /// <summary>Task title. Leading and trailing whitespace is removed.</summary>
    [Required]
    [StringLength(200)]
    public string Title { get; init; } = string.Empty;

    /// <summary>Optional description, stored as sent.</summary>
    [StringLength(4000)]
    public string? Description { get; init; }

    /// <summary>Status of the new task. Defaults to <c>Todo</c>.</summary>
    public ProjectTaskStatus Status { get; init; }

    /// <summary>Optional assignee. The user must work in the project.</summary>
    public Guid? AssigneeId { get; init; }

    /// <summary>Optional due date (<c>YYYY-MM-DD</c>).</summary>
    public DateOnly? Deadline { get; init; }
}
