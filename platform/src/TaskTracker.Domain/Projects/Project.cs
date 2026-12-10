using TaskTracker.Domain.Users;

namespace TaskTracker.Domain.Projects;

public sealed class Project
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Name { get; set; }
    public string? Description { get; set; }
    public List<User> Users { get; } = [];
}
