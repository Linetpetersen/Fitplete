
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Fitplete.Infrastructure.Security;
using Microsoft.IdentityModel.Tokens;
using NUnit.Framework;

namespace Fitplete.Tests.Account;

[TestFixture]
public sealed class JwtTokenServiceTests
{
    private static JwtTokenService CreateService()
    {
        byte[] key = RandomNumberGenerator.GetBytes(64);

        return new JwtTokenService(
            "Fitplete.API",
            "Fitplete.Mobile",
            Convert.ToBase64String(key));
    }

    [Test]
    public void CreateAccessToken_ValidUserId_ReturnsToken()
    {
        var service = CreateService();
        Guid userId = Guid.NewGuid();

        string token = service.CreateAccessToken(userId);

        Assert.That(token, Is.Not.Empty);
    }

    [Test]
    public void CreateAccessToken_ContainsCorrectUserId()
    {
        var service = CreateService();
        Guid userId = Guid.NewGuid();

        string token = service.CreateAccessToken(userId);

        var handler = new JwtSecurityTokenHandler();
        JwtSecurityToken jwt = handler.ReadJwtToken(token);

        string? subject = jwt.Claims
            .FirstOrDefault(claim => claim.Type == JwtRegisteredClaimNames.Sub)
            ?.Value;

        Assert.That(subject, Is.EqualTo(userId.ToString()));
    }

    [Test]
    public void CreateAccessToken_EmptyUserId_Throws()
    {
        var service = CreateService();

        Assert.Throws<ArgumentException>(() =>
        {
            service.CreateAccessToken(Guid.Empty);
        });
    }
}
