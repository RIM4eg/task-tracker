namespace TaskTracker.Application.Projects;

public sealed class ProjectService(IProjectRepository repository, ProjectMapper mapper) : IProjectService
{
    public async Task<IReadOnlyList<ProjectDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var projects = await repository.ListAsync(cancellationToken);
        return [.. projects.Select(mapper.ToDto)];
    }

    public async Task<ProjectDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await repository.GetByIdAsync(id, cancellationToken);
        return mapper.ToDtoOrNull(project);
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectModel model, CancellationToken cancellationToken = default)
    {
        var project = mapper.ToEntity(model);

        await repository.AddAsync(project, cancellationToken);
        return mapper.ToDto(project);
    }

    public async Task<ProjectDto?> UpdateAsync(
        Guid id,
        UpdateProjectModel model,
        CancellationToken cancellationToken = default)
    {
        var project = await repository.GetByIdAsync(id, cancellationToken);
        if (project is null)
        {
            return null;
        }

        mapper.Update(model, project);

        await repository.UpdateAsync(project, cancellationToken);
        return mapper.ToDto(project);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        repository.DeleteAsync(id, cancellationToken);
}
