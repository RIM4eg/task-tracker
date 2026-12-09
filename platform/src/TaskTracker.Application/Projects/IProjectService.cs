namespace TaskTracker.Application.Projects;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<ProjectDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProjectDto> CreateAsync(CreateProjectModel model, CancellationToken cancellationToken = default);

    /// <returns>The updated project, or <see langword="null"/> when it does not exist.</returns>
    Task<ProjectDto?> UpdateAsync(Guid id, UpdateProjectModel model, CancellationToken cancellationToken = default);

    /// <returns><see langword="true"/> when the project existed and was deleted.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
