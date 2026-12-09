namespace TaskTracker.Domain.Users;

public sealed class User
{
    public required Guid Id { get; init; }
    public required string DisplayName { get; init; }
    public required string Email { get; init; }
    public required DateTimeOffset CreatedAtUtc { get; init; }
}
