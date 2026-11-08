
namespace Fitplete.Domain.Account;

public sealed class RefreshSession
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? RevokedAtUtc { get; private set; }

    private RefreshSession()
    {
    }

    public RefreshSession(
        Guid userId,
        string tokenHash,
        DateTime expiresAtUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "A valid user ID is required.",
                nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException(
                "Token hash is required.",
                nameof(tokenHash));
        }

        DateTime nowUtc = DateTime.UtcNow;

        if (expiresAtUtc.Kind != DateTimeKind.Utc ||
            expiresAtUtc <= nowUtc)
        {
            throw new ArgumentException(
                "Expiration must be a future UTC time.",
                nameof(expiresAtUtc));
        }

        Id = Guid.NewGuid();
        UserId = userId;
        TokenHash = tokenHash;
        CreatedAtUtc = nowUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public bool IsActive(DateTime nowUtc)
    {
        return RevokedAtUtc is null && nowUtc < ExpiresAtUtc;
    }

    public void Revoke(DateTime nowUtc)
    {
        if (RevokedAtUtc is not null)
        {
            return;
        }

        RevokedAtUtc = nowUtc;
    }
}
