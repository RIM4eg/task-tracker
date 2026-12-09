namespace TaskTracker.Application.Users;

public sealed record UserDto(Guid Id, string DisplayName, string Email, DateTimeOffset CreatedAtUtc);
