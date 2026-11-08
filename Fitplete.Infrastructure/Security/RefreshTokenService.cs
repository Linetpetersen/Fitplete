using System.Security.Cryptography;
using System.Text;
using Fitplete.Application.Account.Interfaces;

namespace Fitplete.Infrastructure.Security;

public sealed class RefreshTokenService : IRefreshTokenService
{
    public string GenerateToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(64);

        return Convert.ToBase64String(bytes);
    }

    public string HashToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException(
                "Refresh token cannot be empty.",
                nameof(token));
        }

        byte[] bytes = Encoding.UTF8.GetBytes(token);
        byte[] hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}
