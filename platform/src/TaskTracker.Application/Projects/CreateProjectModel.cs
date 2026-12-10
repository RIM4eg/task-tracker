using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Projects;

/// <summary>Values for a new project.</summary>
public sealed record CreateProjectModel
{
    /// <summary>Project name. Leading and trailing whitespace is removed.</summary>
    [Required]
    [StringLength(200)]
    public string Name { get; init; } = string.Empty;

    /// <summary>Optional description, stored as sent.</summary>
    [StringLength(2000)]
    public string? Description { get; init; }
}
