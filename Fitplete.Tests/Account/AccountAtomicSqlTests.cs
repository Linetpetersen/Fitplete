using System.Data.Common;
using Fitplete.Domain.Account;
using Fitplete.Domain.Cycle;
using Fitplete.Infrastructure.Persistence;
using Fitplete.Infrastructure.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Fitplete.Application.Account.Exceptions;
using Fitplete.Application.Account.Interfaces;
using Fitplete.Application.Account.Services;

namespace Fitplete.Tests.Account;

[TestFixture, NonParallelizable, Category("SqlIntegration")]
public sealed class AccountAtomicSqlTests
{
    private string? _connection, _databaseName;

    [OneTimeSetUp]
    public async Task CreateIsolatedDatabase()
    {
        string? server = Environment.GetEnvironmentVariable("FITPLETE_SQL_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(server)) Assert.Ignore("Set FITPLETE_SQL_TEST_CONNECTION to run against a disposable SQL Server database.");
        _databaseName = "Fitplete_Test_Atomic_" + Guid.NewGuid().ToString("N");
        var builder = new SqlConnectionStringBuilder(server!) { InitialCatalog = _databaseName };
        _connection = builder.ConnectionString;
        await using var context = Context();
        await context.Database.EnsureCreatedAsync();
    }

    [OneTimeTearDown]
    public async Task RemoveIsolatedDatabase()
    {
        if (_connection is null || _databaseName is null) return;
        if (!_databaseName.StartsWith("Fitplete_Test_Atomic_", StringComparison.Ordinal) ||
            new SqlConnectionStringBuilder(_connection).InitialCatalog != _databaseName)
            throw new InvalidOperationException("Refusing to delete a database outside this fixture.");
        await using var context = Context();
        await context.Database.EnsureDeletedAsync();
    }

    [Test]
    public async Task PasswordAndSessionRevocation_CommitTogether_AndOnlyAffectOwner()
    {
        await using var context = Context(); var (owner, other) = await SeedAsync(context);
        var sessions = await context.RefreshSessions.Where(s => s.UserId == owner.Id).ToListAsync();
        await new UserRepository(context).ChangePasswordAndRevokeSessionsAsync(owner.Id, "old-hash", "new-hash", DateTime.UtcNow);
        Assert.That(owner.PasswordHash, Is.EqualTo("new-hash"), "Tracked entities must match the committed data");
        Assert.That(sessions.All(s => s.RevokedAtUtc.HasValue), Is.True);
        Assert.That(context.ChangeTracker.HasChanges(), Is.False);
        await using var verify = Context();
        Assert.That((await verify.Users.SingleAsync(u => u.Id == owner.Id)).PasswordHash, Is.EqualTo("new-hash"));
        Assert.That(await verify.RefreshSessions.CountAsync(s => s.UserId == owner.Id && s.RevokedAtUtc == null), Is.Zero);
        Assert.That((await verify.Users.SingleAsync(u => u.Id == other.Id)).PasswordHash, Is.EqualTo("old-hash"));
        Assert.That(await verify.RefreshSessions.CountAsync(s => s.UserId == other.Id && s.RevokedAtUtc == null), Is.EqualTo(2));
    }

    [Test]
    public async Task StaleProfileSave_PreservesConcurrentPasswordChange()
    {
        await using var profileContext = Context();
        var (owner, _) = await SeedAsync(profileContext);
        owner.UpdateDetails("UpdatedProfile", owner.Email, owner.BirthDate, "Kvinde", 175.25m, 65.5m);

        // A different request commits while the profile request still holds the old password hash.
        await using (var passwordContext = Context())
            await new UserRepository(passwordContext).ChangePasswordAndRevokeSessionsAsync(
                owner.Id, "old-hash", "new-hash", DateTime.UtcNow);

        await new UserRepository(profileContext).UpdateAsync(owner);
        await using var verify = Context();
        var saved = await verify.Users.SingleAsync(u => u.Id == owner.Id);
        Assert.Multiple(() =>
        {
            Assert.That(saved.PasswordHash, Is.EqualTo("new-hash"));
            Assert.That(saved.UserName, Is.EqualTo("UpdatedProfile"));
            Assert.That(saved.HeightCm, Is.EqualTo(175.25m));
            Assert.That(saved.WeightKg, Is.EqualTo(65.5m));
            Assert.That(saved.CreatedAtUtc, Is.EqualTo(owner.CreatedAtUtc));
        });
        Assert.That(await verify.RefreshSessions.CountAsync(s => s.UserId == owner.Id && s.RevokedAtUtc == null), Is.Zero);
    }

    [Test]
    public async Task DetachedProfileSave_OnlyUpdatesProfileColumns()
    {
        User owner;
        await using (var seed = Context()) (owner, _) = await SeedAsync(seed);
        await using (var passwordContext = Context())
            await new UserRepository(passwordContext).ChangePasswordAndRevokeSessionsAsync(
                owner.Id, "old-hash", "new-hash", DateTime.UtcNow);
        owner.UpdateDetails("DetachedProfile", owner.Email, owner.BirthDate, null, null, null);
        await using (var profile = Context()) await new UserRepository(profile).UpdateAsync(owner);
        await using var verify = Context();
        var saved = await verify.Users.SingleAsync(u => u.Id == owner.Id);
        Assert.That(saved.PasswordHash, Is.EqualTo("new-hash"));
        Assert.That(saved.UserName, Is.EqualTo("DetachedProfile"));
    }

    [Test]
    public async Task FailureDuringRevocation_RollsBackPassword_AndPreservesSessions()
    {
        var failure = new FailRevocation();
        await using var context = Context(failure); var (owner, _) = await SeedAsync(context);
        failure.Enabled = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => new UserRepository(context)
            .ChangePasswordAndRevokeSessionsAsync(owner.Id, "old-hash", "new-hash", DateTime.UtcNow));
        Assert.That(failure.Triggered, Is.True, "The failure must occur after the password update");
        await using var verify = Context();
        Assert.That((await verify.Users.SingleAsync(u => u.Id == owner.Id)).PasswordHash, Is.EqualTo("old-hash"));
        Assert.That(await verify.RefreshSessions.CountAsync(s => s.UserId == owner.Id && s.RevokedAtUtc == null), Is.EqualTo(2));
        Assert.That(owner.PasswordHash, Is.EqualTo("old-hash"));
    }

    [TestCase("OLD-HASH")]
    [TestCase("stale-hash")]
    public async Task StaleOrCaseChangedPasswordHash_IsRejectedWithoutRevokingSessions(string expected)
    {
        await using var context = Context(); var (owner, _) = await SeedAsync(context);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new UserRepository(context)
            .ChangePasswordAndRevokeSessionsAsync(owner.Id, expected, "new-hash", DateTime.UtcNow));
        await using var verify = Context();
        Assert.That((await verify.Users.SingleAsync(u => u.Id == owner.Id)).PasswordHash, Is.EqualTo("old-hash"));
        Assert.That(await verify.RefreshSessions.CountAsync(s => s.UserId == owner.Id && s.RevokedAtUtc == null), Is.EqualTo(2));
    }

    [Test]
    public async Task CycleSql_CountsIntervalAtNewStart_WithoutCountingNewBleedingAsCompleted()
    {
        await using var context = Context(); var (owner, other) = await SeedAsync(context);
        var today = new DateOnly(2026, 11, 23);
        context.CycleProfiles.AddRange(new CycleProfile(owner.Id), new CycleProfile(other.Id));
        for (int i = 0; i < 3; i++)
        {
            var start = today.AddDays(-84 + 28 * i);
            context.MenstrualPeriods.Add(new(owner.Id, start, start.AddDays(4)));
            context.MenstrualPeriods.Add(new(other.Id, start, start.AddDays(4)));
        }
        var current = new MenstrualPeriod(owner.Id, today, null); current.SetExpectedDuration(5);
        context.MenstrualPeriods.Add(current);
        await context.SaveChangesAsync();
        var repository = new CycleRepository(context);
        var stats = await repository.GetStatisticsAsync(owner.Id, today, default);
        var history = await repository.GetPredictionHistoryAsync(owner.Id, today, default);
        Assert.That(stats.CompletedCycleCount, Is.EqualTo(3));
        Assert.That(stats.CompletedPeriodCount, Is.EqualTo(3));
        Assert.That(stats.AverageCycleLength, Is.EqualTo(28));
        Assert.That(history.CycleLengths, Is.EqualTo(new[] { 28, 28, 28 }));
        Assert.That(history.PeriodLengths, Has.Count.EqualTo(3));
        Assert.That((await repository.GetStatisticsAsync(other.Id, today, default)).CompletedCycleCount, Is.EqualTo(2));
    }

    [Test]
    public async Task ConcurrentFailures_LockOnce_AndStaleProfileOrLoginCannotClearTheLock()
    {
        await using var profileContext = Context(); var (owner, _) = await SeedAsync(profileContext);
        await using var pendingContext = Context(); var pendingRepository = new UserRepository(pendingContext);
        var pending = (await pendingRepository.GetByEmailAsync(owner.Email))!;
        int pendingRevision = pending.LoginRevision;
        var clock = new LockoutClock();
        pending.RecordSuccessfulLogin(clock.GetUtcNow().UtcDateTime);
        var failures = await Task.WhenAll(Enumerable.Range(0, 5).Select(async _ =>
        {
            await using var context = Context();
            try { await new AccountService(new UserRepository(context), new LoginHasher(), clock).LoginAsync(new(owner.Email, "wrong")); return (Exception?)null; }
            catch (Exception error) { return error; }
        }));
        Assert.That(failures.Count(e => e is UnauthorizedAccessException), Is.EqualTo(4));
        Assert.That(failures.Count(e => e is LoginLockedException), Is.EqualTo(1));
        Assert.That(await pendingRepository.TrySaveLoginStateAsync(pending, pendingRevision, "old-hash", owner.Email), Is.False,
            "An already verified request must not clear a lock created by a concurrent request");
        owner.UpdateDetails("ChangedDuringLock", owner.Email, owner.BirthDate, null, 170m, 60m);
        await new UserRepository(profileContext).UpdateAsync(owner);
        await using var verify = Context();
        var saved = await verify.Users.SingleAsync(u => u.Id == owner.Id);
        Assert.That(saved.FailedLoginCount, Is.EqualTo(5));
        Assert.That(saved.LoginRevision, Is.EqualTo(5));
        Assert.That(saved.LoginLockedUntilUtc, Is.EqualTo(clock.GetUtcNow().UtcDateTime.AddMinutes(15)));
        Assert.That(saved.UserName, Is.EqualTo("ChangedDuringLock"));

        var hasher = new LoginHasher();
        var service = new AccountService(new UserRepository(verify), hasher, clock);
        await Assert.ThrowsAsync<LoginLockedException>(() => service.LoginAsync(new(owner.Email, "old-hash")));
        Assert.That(hasher.Verifications, Is.Zero);
        clock.Now = clock.Now.AddMinutes(15);
        Assert.That((await service.LoginAsync(new(owner.Email, "old-hash"))).Id, Is.EqualTo(owner.Id));
        await using var afterExpiry = Context();
        var reset = await afterExpiry.Users.SingleAsync(u => u.Id == owner.Id);
        Assert.That(reset.FailedLoginCount, Is.Zero);
        Assert.That(reset.LoginLockedUntilUtc, Is.Null);
    }

    [Test]
    public async Task StalePasswordVerification_CannotCommitLoginState_AfterPasswordChange()
    {
        await using var seed = Context(); var (owner, _) = await SeedAsync(seed);
        await using var attempt = Context(); var repository = new UserRepository(attempt);
        var pending = (await repository.GetByEmailAsync(owner.Email))!;
        int revision = pending.LoginRevision;
        pending.RecordSuccessfulLogin(DateTime.UtcNow);
        await using (var password = Context())
            await new UserRepository(password).ChangePasswordAndRevokeSessionsAsync(owner.Id, "old-hash", "new-hash", DateTime.UtcNow);
        Assert.That(await repository.TrySaveLoginStateAsync(pending, revision, "old-hash", owner.Email), Is.False);
    }

    private sealed class LockoutClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class LoginHasher : IPasswordHasher
    {
        public int Verifications { get; private set; }
        public string HashPassword(string password) => password;
        public bool VerifyPassword(string passwordHash, string password) { Verifications++; return passwordHash == password; }
    }

    private FitpleteDbContext Context(IInterceptor? interceptor = null)
    {
        var options = new DbContextOptionsBuilder<FitpleteDbContext>().UseSqlServer(_connection!);
        if (interceptor is not null) options.AddInterceptors(interceptor);
        return new(options.Options);
    }

    private static async Task<(User Owner, User Other)> SeedAsync(FitpleteDbContext context)
    {
        User NewUser() => new("AtomicTest", Guid.NewGuid().ToString("N") + "@example.com", "old-hash", new(2000, 1, 1), null, null, null);
        var owner = NewUser(); var other = NewUser();
        context.Users.AddRange(owner, other);
        foreach (var user in new[] { owner, other })
        {
            for (int i = 0; i < 2; i++)
                context.RefreshSessions.Add(new(user.Id, Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"), DateTime.UtcNow.AddDays(1)));
        }
        await context.SaveChangesAsync(); return (owner, other);
    }

    private sealed class FailRevocation : DbCommandInterceptor
    {
        public bool Enabled { get; set; }
        public bool Triggered { get; private set; }
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Enabled && command.CommandText.Contains("UPDATE", StringComparison.Ordinal) && command.CommandText.Contains("[RefreshSessions]", StringComparison.Ordinal))
            { Triggered = true; throw new InvalidOperationException("Synthetic session revocation failure"); }
            return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
