using Fitplete.Application.Account.DTOs;
using Fitplete.Application.Account.Interfaces;
using Fitplete.Application.Account.Services;
using Fitplete.Domain.Account;
using Fitplete.Application.Account.Exceptions;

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

    [Test]
    public async Task ChangePassword_UsesAtomicWrite_AndAuthenticatesNewPassword()
    {
        var repository = new FakeUserRepository(); var service = new AccountService(repository, new FakePasswordHasher());
        var created = await service.RegisterAsync(NewRegistration());
        await service.ChangePasswordAsync(created.Id, new("SecurePassword123!", "NewPassword123!"));
        Assert.That(repository.AtomicPasswordWrites, Is.EqualTo(1));
        Assert.That((await service.LoginAsync(new("test@example.com", "NewPassword123!"))).Id, Is.EqualTo(created.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new("test@example.com", "SecurePassword123!")));
    }

    [TestCase("WrongPassword123!", "NewPassword123!")]
    [TestCase("SecurePassword123!", "short")]
    public async Task ChangePassword_InvalidInput_PerformsNoWrite(string current, string replacement)
    {
        var repository = new FakeUserRepository(); var service = new AccountService(repository, new FakePasswordHasher());
        var created = await service.RegisterAsync(NewRegistration());
        Assert.That(async () => await service.ChangePasswordAsync(created.Id, new(current, replacement)), Throws.Exception);
        Assert.That(repository.AtomicPasswordWrites, Is.Zero);
        Assert.That((await service.LoginAsync(new("test@example.com", "SecurePassword123!"))).Id, Is.EqualTo(created.Id));
    }

    [Test]
    public async Task FiveFailures_LockLogin_BeforeCheckingEvenTheCorrectPassword()
    {
        var repository = new FakeUserRepository(); var hasher = new FakePasswordHasher(); var clock = new LoginClock();
        var service = new AccountService(repository, hasher, clock);
        var created = await service.RegisterAsync(NewRegistration());
        for (int i = 0; i < 4; i++)
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new(" TEST@EXAMPLE.COM ", "WrongPassword")));
        var locked = await Assert.ThrowsAsync<LoginLockedException>(() => service.LoginAsync(new("test@example.com", "WrongPassword")));
        Assert.That(locked!.RetryAfterSeconds, Is.EqualTo(900));
        var user = (await repository.GetByIdAsync(created.Id))!;
        var until = user.LoginLockedUntilUtc;
        clock.Now = clock.Now.AddMinutes(2);
        await Assert.ThrowsAsync<LoginLockedException>(() => service.LoginAsync(new("test@example.com", "SecurePassword123!")));
        await Assert.ThrowsAsync<LoginLockedException>(() => service.LoginAsync(new("test@example.com", "WrongPassword")));
        Assert.That(hasher.VerifyCalls, Is.EqualTo(5), "No password may be checked while locked");
        Assert.That(user.FailedLoginCount, Is.EqualTo(5));
        Assert.That(user.LoginLockedUntilUtc, Is.EqualTo(until), "Rejected requests must not extend the lock");
        clock.Now = clock.Now.AddMinutes(13);
        Assert.That((await service.LoginAsync(new("test@example.com", "SecurePassword123!"))).Id, Is.EqualTo(created.Id));
        Assert.That(user.FailedLoginCount, Is.Zero);
        Assert.That(user.LoginLockedUntilUtc, Is.Null);
    }

    [Test]
    public async Task SuccessfulLogin_ResetsEarlierFailures_AndOtherUsersAreNotLocked()
    {
        var repository = new FakeUserRepository(); var service = new AccountService(repository, new FakePasswordHasher(), new LoginClock());
        var created = await service.RegisterAsync(NewRegistration());
        for (int i = 0; i < 4; i++)
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new("test@example.com", "Wrong")));
        await service.LoginAsync(new("test@example.com", "SecurePassword123!"));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new("test@example.com", "Wrong")));
        Assert.That((await repository.GetByIdAsync(created.Id))!.FailedLoginCount, Is.EqualTo(1));
        var other = await service.RegisterAsync(NewRegistration() with { Email = "other@example.com" });
        for (int i = 0; i < 3; i++)
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.LoginAsync(new("test@example.com", "Wrong")));
        await Assert.ThrowsAsync<LoginLockedException>(() => service.LoginAsync(new("test@example.com", "Wrong")));
        Assert.That((await service.LoginAsync(new("other@example.com", "SecurePassword123!"))).Id, Is.EqualTo(other.Id));
    }

    private sealed class LoginClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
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
        public int AtomicPasswordWrites { get; private set; }

        public Task<bool> TrySaveLoginStateAsync(User user, int expectedRevision, string expectedPasswordHash,
            string expectedEmail, CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task ChangePasswordAndRevokeSessionsAsync(Guid userId, string expectedPasswordHash,
            string newPasswordHash, DateTime revokedAtUtc, CancellationToken cancellationToken = default)
        {
            Assert.That(_users[userId].PasswordHash, Is.EqualTo(expectedPasswordHash));
            AtomicPasswordWrites++;
            _users[userId].ChangePasswordHash(newPasswordHash);
            return Task.CompletedTask;
        }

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
        public int VerifyCalls { get; private set; }
        public string HashPassword(string password)
        {
            return $"fake-hash:{password}";
        }

        public bool VerifyPassword(
            string passwordHash,
            string password)
        {
            VerifyCalls++;
            return passwordHash == HashPassword(password);
        }
    }
}
