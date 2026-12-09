using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Exceptions;
using TaskTracker.Application.Users;
using Xunit;

namespace TaskTracker.Api.IntegrationTests;

[Collection(ApiIntegrationTestCollection.Name)]
public sealed class UserRepositoryIntegrationTests(ApiTestFixture fixture)
{
    [Fact]
    public async Task RepositoryPersistsAndRetrievesUsers()
    {
        var user = await fixture.AddUserAsync("Repository user", $"repository-{Guid.NewGuid():N}@example.com");
        await using var scope = fixture.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var persisted = await repository.GetByIdAsync(user.Id);

        Assert.NotNull(persisted);
        Assert.Equal(user.Email, persisted.Email);
        Assert.Equal(user.DisplayName, persisted.DisplayName);
    }

    [Fact]
    public async Task RepositoryEnforcesUniqueEmailConstraint()
    {
        var suffix = Guid.NewGuid().ToString("N");
        await fixture.AddUserAsync("First", $"duplicate-{suffix}@example.com");

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.AddUserAsync("Second", $"duplicate-{suffix}@example.com"));
        Assert.IsType<DbUpdateException>(exception.InnerException);
    }
}
