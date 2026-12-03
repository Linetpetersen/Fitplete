using Fitplete.Domain.Account;

namespace Fitplete.Application.Account.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);
    Task<bool> TrySaveLoginStateAsync(User user, int expectedRevision, string expectedPasswordHash,
        string expectedEmail, CancellationToken cancellationToken = default);
    Task ChangePasswordAndRevokeSessionsAsync(Guid userId, string expectedPasswordHash,
        string newPasswordHash, DateTime revokedAtUtc, CancellationToken cancellationToken = default);
    Task DeleteAsync(User user, CancellationToken cancellationToken = default);
}
