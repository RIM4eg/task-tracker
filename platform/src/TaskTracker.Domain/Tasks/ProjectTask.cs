namespace TaskTracker.Domain.Tasks;

public sealed class ProjectTask
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid ProjectId { get; init; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public ProjectTaskStatus Status { get; set; }
    public Guid? AssigneeId { get; set; }
    public DateOnly? Deadline { get; set; }
}
