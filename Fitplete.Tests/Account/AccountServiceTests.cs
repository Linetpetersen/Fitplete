using Fitplete.Application.Account.DTOs;
using Fitplete.Application.Account.Interfaces;
using Fitplete.Application.Account.Services;
using Fitplete.Domain.Account;

namespace Fitplete.Tests.Account;

[TestFixture]
public class AccountServiceTests
{
    [Test]
    public async Task RegisterAsync_SavesUserAndNormalizesEmail()
    {
        var repository = new FakeUserRepository();
        var service = new AccountService(
            repository, new FakePasswordHasher());

        var response = await service.RegisterAsync(NewRegistration());

        Assert.That(response.Email, Is.EqualTo("test@example.com"));
        Assert.That(
            await repository.GetByIdAsync(response.Id),
            Is.Not.Null);
    }

    [Test]
    public async Task RegisterAsync_DuplicateEmail_Throws()
    {
        var repository = new FakeUserRepository();
        var service = new AccountService(
            repository, new FakePasswordHasher());

        await service.RegisterAsync(NewRegistration());

        await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
            {
                await service.RegisterAsync(NewRegistration());
            });
    }

    [Test]
    public async Task LoginAsync_IncorrectPassword_Throws()
    {
        var repository = new FakeUserRepository();
        var service = new AccountService(
            repository, new FakePasswordHasher());

        await service.RegisterAsync(NewRegistration());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
            {
                await service.LoginAsync(
                    new LoginUserRequest(
                        "test@example.com",
                        "wrong-password"));
            });
    }

    [Test]
    public async Task UpdateProfileAsync_ChangesProfile()
    {
        var repository = new FakeUserRepository();
        var service = new AccountService(
            repository, new FakePasswordHasher());

        var created = await service.RegisterAsync(NewRegistration());

        var request = new UpdateUserRequest(
            "UpdatedUser",
            "updated@example.com",
            new DateOnly(2000, 1, 1),
            null,
            175m,
            65m);

        var updated = await service.UpdateProfileAsync(
            created.Id, request);

        Assert.That(updated.UserName, Is.EqualTo("UpdatedUser"));
        Assert.That(updated.Email, Is.EqualTo("updated@example.com"));
        Assert.That(updated.HeightCm, Is.EqualTo(175m));
        Assert.That(updated.WeightKg, Is.EqualTo(65m));
    }

    private static RegisterUserRequest NewRegistration()
    {
        return new RegisterUserRequest(
            "TestUser",
            "  TEST@EXAMPLE.COM  ",
            "SecurePassword123!",
            new DateOnly(2000, 1, 1),
            null,
            168m,
            57m);
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly Dictionary<Guid, User> _users = new();

        public Task<User?> GetByIdAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            _users.TryGetValue(id, out var user);

            return Task.FromResult(user);
        }

        public Task<User?> GetByEmailAsync(
            string normalizedEmail,
            CancellationToken cancellationToken = default)
        {
            var user = _users.Values.FirstOrDefault(
                x => x.Email == normalizedEmail);

            return Task.FromResult(user);
        }

        public Task AddAsync(
            User user,
            CancellationToken cancellationToken = default)
        {
            _users.Add(user.Id, user);

            return Task.CompletedTask;
        }

        public Task UpdateAsync(
            User user,
            CancellationToken cancellationToken = default)
        {
            _users[user.Id] = user;

            return Task.CompletedTask;
        }

        public Task DeleteAsync(
            User user,
            CancellationToken cancellationToken = default)
        {
            _users.Remove(user.Id);

            return Task.CompletedTask;
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string HashPassword(string password)
        {
            return $"fake-hash:{password}";
        }

        public bool VerifyPassword(
            string passwordHash,
            string password)
        {
            return passwordHash == HashPassword(password);
        }
    }
}