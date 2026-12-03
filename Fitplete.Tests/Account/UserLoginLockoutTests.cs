using Fitplete.Domain.Account;

namespace Fitplete.Tests.Account;

[TestFixture]
public sealed class UserLoginLockoutTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    private static User NewUser() => new("LoginTest", "login@example.com", "hash", new(2000, 1, 1), null, null, null);

    [Test]
    public void FifthFailure_StartsFifteenMinuteLock_AndFurtherRequestsCannotExtendIt()
    {
        var user = NewUser();
        for (int i = 0; i < 4; i++) user.RecordFailedLogin(Now);
        Assert.That(user.IsLoginLocked(Now), Is.False);
        user.RecordFailedLogin(Now.AddMinutes(1));
        Assert.That(user.LoginLockedUntilUtc, Is.EqualTo(Now.AddMinutes(16)));
        Assert.That(user.IsLoginLocked(Now.AddMinutes(16).AddTicks(-1)), Is.True);
        Assert.That(user.IsLoginLocked(Now.AddMinutes(16)), Is.False);
        user.RecordFailedLogin(Now.AddMinutes(10));
        Assert.That(user.FailedLoginCount, Is.EqualTo(5));
        Assert.That(user.LoginRevision, Is.EqualTo(5));
        Assert.That(user.LoginLockedUntilUtc, Is.EqualTo(Now.AddMinutes(16)));
        Assert.Throws<InvalidOperationException>(() => user.RecordSuccessfulLogin(Now.AddMinutes(10)));
    }

    [Test]
    public void FirstFailureAfterLockExpires_StartsFreshRound_OfFiveAttempts()
    {
        var user = NewUser();
        for (int i = 0; i < 5; i++) user.RecordFailedLogin(Now);
        user.RecordFailedLogin(Now.AddMinutes(15));
        Assert.That(user.FailedLoginCount, Is.EqualTo(1));
        Assert.That(user.LoginLockedUntilUtc, Is.Null);
        for (int i = 0; i < 4; i++) user.RecordFailedLogin(Now.AddMinutes(15));
        Assert.That(user.LoginLockedUntilUtc, Is.EqualTo(Now.AddMinutes(30)));
    }

    [Test]
    public void OldFailuresExpire_AtTheWindowBoundary()
    {
        var user = NewUser();
        for (int i = 0; i < 4; i++) user.RecordFailedLogin(Now);
        user.RecordFailedLogin(Now.AddMinutes(15));
        Assert.That(user.FailedLoginCount, Is.EqualTo(1));
        Assert.That(user.FailedLoginWindowStartedAtUtc, Is.EqualTo(Now.AddMinutes(15)));
        Assert.That(user.IsLoginLocked(Now.AddMinutes(15)), Is.False);
    }
}
