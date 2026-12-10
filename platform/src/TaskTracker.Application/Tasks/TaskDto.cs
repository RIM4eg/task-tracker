using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

/// <summary>An engineering task in a project.</summary>
/// <param name="Id">Task identifier.</param>
/// <param name="ProjectId">Identifier of the project the task belongs to.</param>
/// <param name="Title">Task title.</param>
/// <param name="Description">Optional task description; <see langword="null"/> when not set.</param>
/// <param name="Status">Current status of the task.</param>
/// <param name="AssigneeId">Identifier of the project user doing the task; <see langword="null"/> when unassigned.</param>
/// <param name="Deadline">Optional due date (<c>YYYY-MM-DD</c>); <see langword="null"/> when not set.</param>
public sealed record TaskDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string? Description,
    ProjectTaskStatus Status,
    Guid? AssigneeId,
    DateOnly? Deadline);
