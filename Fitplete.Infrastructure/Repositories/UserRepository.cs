
using Fitplete.Application.Account.Interfaces;
using Fitplete.Domain.Account;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly FitpleteDbContext _context;

    public UserRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users.FirstOrDefaultAsync(
            user => user.Id == id,
            cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        return await _context.Users.AsNoTracking().FirstOrDefaultAsync(
            user => user.Email == normalizedEmail,
            cancellationToken);
    }

    public async Task AddAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(
            user,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        // Profile updates must never write a password loaded before a concurrent password change.
        var entry = _context.Entry(user);
        if (entry.State == EntityState.Detached) _context.Users.Attach(user);
        foreach (var property in entry.Properties)
            property.IsModified = property.Metadata.Name is nameof(User.UserName) or nameof(User.Email)
                or nameof(User.BirthDate) or nameof(User.Gender) or nameof(User.HeightCm) or nameof(User.WeightKg);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TrySaveLoginStateAsync(User user, int expectedRevision, string expectedPasswordHash,
        string expectedEmail, CancellationToken cancellationToken = default)
    {
        int changed = await _context.Users
            .Where(current => current.Id == user.Id && current.LoginRevision == expectedRevision &&
                current.Email == expectedEmail &&
                EF.Functions.Collate(current.PasswordHash, "Latin1_General_100_BIN2") == expectedPasswordHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(current => current.FailedLoginCount, user.FailedLoginCount)
                .SetProperty(current => current.FailedLoginWindowStartedAtUtc, user.FailedLoginWindowStartedAtUtc)
                .SetProperty(current => current.LoginLockedUntilUtc, user.LoginLockedUntilUtc)
                .SetProperty(current => current.LoginRevision, user.LoginRevision), cancellationToken);
        return changed == 1;
    }

    public async Task ChangePasswordAndRevokeSessionsAsync(Guid userId, string expectedPasswordHash,
        string newPasswordHash, DateTime revokedAtUtc, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        int changed = await _context.Users
            .Where(user => user.Id == userId && EF.Functions.Collate(user.PasswordHash, "Latin1_General_100_BIN2") == expectedPasswordHash)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.PasswordHash, newPasswordHash), cancellationToken);
        if (changed != 1)
            throw new UnauthorizedAccessException("The password changed while the request was being processed.");

        await _context.RefreshSessions
            .Where(session => session.UserId == userId && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAtUtc, (DateTime?)revokedAtUtc), cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // ExecuteUpdate bypasses tracking; keep entities already loaded in this request consistent.
        foreach (var entry in _context.ChangeTracker.Entries<User>().Where(entry => entry.Entity.Id == userId).ToArray())
        {
            var hash = entry.Property(user => user.PasswordHash);
            hash.CurrentValue = hash.OriginalValue = newPasswordHash; hash.IsModified = false;
        }
        foreach (var entry in _context.ChangeTracker.Entries<RefreshSession>()
            .Where(entry => entry.Entity.UserId == userId && entry.Entity.RevokedAtUtc is null).ToArray())
        {
            var revoked = entry.Property(session => session.RevokedAtUtc);
            revoked.CurrentValue = revoked.OriginalValue = revokedAtUtc; revoked.IsModified = false;
        }
    }

    public async Task DeleteAsync(
        User user,
        CancellationToken cancellationToken = default)
    {
        _context.Users.Remove(user);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
