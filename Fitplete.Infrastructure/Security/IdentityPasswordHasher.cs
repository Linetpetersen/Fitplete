
using Fitplete.Application.Account.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace Fitplete.Infrastructure.Security;

public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<object> _hasher = new();

    public string HashPassword(string password)
    {
        return _hasher.HashPassword(new object(), password);
    }

    public bool VerifyPassword(string passwordHash, string password)
    {
        PasswordVerificationResult result =
            _hasher.VerifyHashedPassword(
                new object(),
                passwordHash,
                password);

        return result != PasswordVerificationResult.Failed;
    }
}