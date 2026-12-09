using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Projects;

/// <summary>Replacement values for an existing project.</summary>
public sealed record UpdateProjectModel
{
    /// <summary>Project name. Leading and trailing whitespace is removed.</summary>
    [Required]
    [StringLength(200)]
    public string Name { get; init; } = string.Empty;

    /// <summary>Optional description, stored as sent. Omitting it clears the description.</summary>
    [StringLength(2000)]
    public string? Description { get; init; }
}
