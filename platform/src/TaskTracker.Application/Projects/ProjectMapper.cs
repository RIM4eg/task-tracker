using Riok.Mapperly.Abstractions;
using TaskTracker.Domain.Projects;

namespace TaskTracker.Application.Projects;

[Mapper]
public partial class ProjectMapper
{
    [MapperIgnoreTarget(nameof(Project.Id))]
    [MapProperty(nameof(CreateProjectModel.Name), nameof(Project.Name), Use = nameof(Trim))]
    public partial Project ToEntity(CreateProjectModel model);

    [MapperIgnoreTarget(nameof(Project.Id))]
    [MapProperty(nameof(UpdateProjectModel.Name), nameof(Project.Name), Use = nameof(Trim))]
    public partial void Update(UpdateProjectModel model, [MappingTarget] Project project);

    [MapperIgnoreSource(nameof(Project.Users))]
    public partial ProjectDto ToDto(Project project);

    [MapperIgnoreSource(nameof(Project.Users))]
    public partial ProjectDto? ToDtoOrNull(Project? project);

    [UserMapping(Default = false)]
    private static string Trim(string value) => value.Trim();
}
