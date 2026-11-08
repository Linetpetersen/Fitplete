using Fitplete.Domain.Account;

namespace Fitplete.Tests.Account;

[TestFixture]
public sealed class RefreshSessionTests
{
    [Test]
    public void Constructor_ValidArguments_CreatesSession()
    {
        Guid userId = Guid.NewGuid();

        var session = new RefreshSession(
            userId,
            "test-token-hash",
            DateTime.UtcNow.AddDays(30));

        Assert.That(session.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(session.UserId, Is.EqualTo(userId));
        Assert.That(session.RevokedAtUtc, Is.Null);
    }

    [Test]
    public void IsActive_ValidSession_ReturnsTrue()
    {
        var session = new RefreshSession(
            Guid.NewGuid(),
            "test-token-hash",
            DateTime.UtcNow.AddDays(30));

        bool isActive = session.IsActive(DateTime.UtcNow);

        Assert.That(isActive, Is.True);
    }

    [Test]
    public void IsActive_ExpiredSession_ReturnsFalse()
    {
        var session = new RefreshSession(
            Guid.NewGuid(),
            "test-token-hash",
            DateTime.UtcNow.AddDays(30));

        bool isActive = session.IsActive(
            DateTime.UtcNow.AddDays(31));

        Assert.That(isActive, Is.False);
    }

    [Test]
    public void Revoke_ActiveSession_BecomesInactive()
    {
        var session = new RefreshSession(
            Guid.NewGuid(),
            "test-token-hash",
            DateTime.UtcNow.AddDays(30));

        session.Revoke(DateTime.UtcNow);

        Assert.That(session.RevokedAtUtc, Is.Not.Null);
        Assert.That(session.IsActive(DateTime.UtcNow), Is.False);
    }
}
