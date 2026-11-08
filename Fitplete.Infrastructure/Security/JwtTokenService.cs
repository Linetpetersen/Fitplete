
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using Fitplete.Application.Account.Interfaces;

namespace Fitplete.Infrastructure.Security;

public sealed class JwtTokenService : ITokenService
{
    private readonly string _issuer;
    private readonly string _audience;
    private readonly SigningCredentials _credentials;

    public JwtTokenService(
        string issuer,
        string audience,
        string signingKeyBase64)
    {
        if (string.IsNullOrWhiteSpace(issuer))
        {
            throw new ArgumentException(
                "Issuer is required.", nameof(issuer));
        }

        if (string.IsNullOrWhiteSpace(audience))
        {
            throw new ArgumentException(
                "Audience is required.", nameof(audience));
        }

        if (string.IsNullOrWhiteSpace(signingKeyBase64))
        {
            throw new ArgumentException(
                "Signing key is required.", nameof(signingKeyBase64));
        }

        byte[] key = Convert.FromBase64String(signingKeyBase64);

        if (key.Length < 32)
        {
            throw new ArgumentException(
                "Signing key must contain at least 32 bytes.",
                nameof(signingKeyBase64));
        }

        _issuer = issuer;
        _audience = audience;

        _credentials = new SigningCredentials(
            new SymmetricSecurityKey(key),
            SecurityAlgorithms.HmacSha256);
    }

    public string CreateAccessToken(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid user ID is required.",
                nameof(userId));
        }

        DateTime nowUtc = DateTime.UtcNow;

        List<Claim> claims =
        [
            new Claim(
                JwtRegisteredClaimNames.Sub,
                userId.ToString()),

            new Claim(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString())
        ];

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: nowUtc,
            expires: nowUtc.AddMinutes(15),
            signingCredentials: _credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
