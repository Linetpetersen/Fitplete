
using Fitplete.Domain.Account;

namespace Fitplete.Application.Account.Interfaces;

public interface IRefreshSessionRepository
{
    Task<RefreshSession?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        RefreshSession session,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        RefreshSession session,
        CancellationToken cancellationToken = default);

    Task RevokeAllForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<bool> TryRotateAsync(
        string currentTokenHash,
        RefreshSession replacement,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);

    Task<bool> TryRevokeAsync(
        string tokenHash,
        DateTime nowUtc,
        CancellationToken cancellationToken = default);
}
