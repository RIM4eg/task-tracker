using Riok.Mapperly.Abstractions;
using TaskTracker.Domain.Users;

namespace TaskTracker.Application.Users;

[Mapper]
public partial class UserMapper
{
    public partial User ToEntity(CreateUserModel request, Guid id, DateTimeOffset createdAtUtc);

    public partial UserDto ToResponse(User user);

    public partial UserDto? ToResponseOrNull(User? user);

}
