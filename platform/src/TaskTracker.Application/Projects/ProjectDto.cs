namespace TaskTracker.Application.Projects;

/// <summary>A project that groups engineering tasks.</summary>
/// <param name="Id">Project identifier.</param>
/// <param name="Name">Project name.</param>
/// <param name="Description">Optional project description; <see langword="null"/> when not set.</param>
public sealed record ProjectDto(Guid Id, string Name, string? Description);
