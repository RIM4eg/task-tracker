using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Users;

namespace TaskTracker.Application.Users;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Project>> ListProjectsAsync(Guid userId, CancellationToken cancellationToken = default);
}
