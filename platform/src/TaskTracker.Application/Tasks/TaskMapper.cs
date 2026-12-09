using Riok.Mapperly.Abstractions;
using TaskTracker.Domain.Tasks;

namespace TaskTracker.Application.Tasks;

[Mapper]
public partial class TaskMapper
{
    [MapperIgnoreTarget(nameof(ProjectTask.Id))]
    [MapProperty(nameof(CreateTaskModel.Title), nameof(ProjectTask.Title), Use = nameof(Trim))]
    public partial ProjectTask ToEntity(CreateTaskModel model, Guid projectId);

    [MapperIgnoreTarget(nameof(ProjectTask.Id))]
    [MapperIgnoreTarget(nameof(ProjectTask.ProjectId))]
    [MapProperty(nameof(UpdateTaskModel.Title), nameof(ProjectTask.Title), Use = nameof(Trim))]
    public partial void Update(UpdateTaskModel model, [MappingTarget] ProjectTask task);

    public partial TaskDto ToDto(ProjectTask task);

    public partial TaskDto? ToDtoOrNull(ProjectTask? task);

    [UserMapping(Default = false)]
    private static string Trim(string value) => value.Trim();
}
