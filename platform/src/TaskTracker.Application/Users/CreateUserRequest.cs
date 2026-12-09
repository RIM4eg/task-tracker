using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Application.Users;

public sealed record CreateUserModel
{
    [Required]
    [StringLength(120)]
    public string DisplayName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(320)]
    public string Email { get; init; } = string.Empty;
}
