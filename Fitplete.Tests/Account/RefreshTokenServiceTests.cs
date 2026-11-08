using Fitplete.Infrastructure.Security;
using NUnit.Framework;

namespace Fitplete.Tests.Account;

[TestFixture]
public sealed class RefreshTokenServiceTests
{
    [Test]
    public void GenerateToken_CreatesDifferentTokens()
    {
        var service = new RefreshTokenService();

        string first = service.GenerateToken();
        string second = service.GenerateToken();

        Assert.That(first, Is.Not.EqualTo(second));
    }

    [Test]
    public void HashToken_ReturnsConsistentHash()
    {
        var service = new RefreshTokenService();

        string token = service.GenerateToken();

        string first = service.HashToken(token);
        string second = service.HashToken(token);

        Assert.That(first, Is.EqualTo(second));
        Assert.That(first, Has.Length.EqualTo(64));
    }

    [Test]
    public void HashToken_EmptyToken_Throws()
    {
        var service = new RefreshTokenService();

        Assert.Throws<ArgumentException>(() =>
        {
            service.HashToken(string.Empty);
        });
    }
}
