using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Users;
using TaskTracker.Domain.Projects;
using TaskTracker.Domain.Users;

namespace TaskTracker.Infrastructure.Users;

public sealed class UserRepository(TaskTrackerDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.Email == email, cancellationToken);

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Users
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await dbContext.Users.AddAsync(user, cancellationToken);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException postgresException &&
            postgresException.SqlState == PostgresErrorCodes.UniqueViolation &&
            postgresException.ConstraintName == "ix_users_email")
        {
            throw new ConflictException($"A user with email '{user.Email}' already exists.", exception);
        }
    }

    public async Task<IReadOnlyList<Project>> ListProjectsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Projects
            .AsNoTracking()
            .Where(project => project.Users.Any(user => user.Id == userId))
            .OrderBy(project => project.Name)
            .ThenBy(project => project.Id)
            .ToListAsync(cancellationToken);
}
