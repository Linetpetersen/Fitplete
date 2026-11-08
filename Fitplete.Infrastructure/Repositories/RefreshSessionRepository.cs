using Fitplete.Application.Account.Interfaces;
using Fitplete.Domain.Account;
using Fitplete.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Fitplete.Infrastructure.Repositories;

public sealed class RefreshSessionRepository : IRefreshSessionRepository
{
    private readonly FitpleteDbContext _context;

    public RefreshSessionRepository(FitpleteDbContext context)
    {
        _context = context;
    }

    public async Task<RefreshSession?> GetByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        return await _context.RefreshSessions.FirstOrDefaultAsync(
            session => session.TokenHash == tokenHash,
            cancellationToken);
    }

    public async Task AddAsync(
        RefreshSession session,
        CancellationToken cancellationToken = default)
    {
        await _context.RefreshSessions.AddAsync(
            session,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(
        RefreshSession session,
        CancellationToken cancellationToken = default)
    {
        _context.RefreshSessions.Update(session);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        List<RefreshSession> sessions = await _context.RefreshSessions
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        DateTime nowUtc = DateTime.UtcNow;

        foreach (RefreshSession session in sessions)
        {
            session.Revoke(nowUtc);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TryRotateAsync(
        string currentTokenHash,
        RefreshSession replacement,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        DateTime? revokedAtUtc = nowUtc;

        int affectedRows = await _context.RefreshSessions
            .Where(session =>
                session.TokenHash == currentTokenHash &&
                session.RevokedAtUtc == null &&
                session.ExpiresAtUtc > nowUtc)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    session => session.RevokedAtUtc,
                    session => revokedAtUtc),
                cancellationToken);

        if (affectedRows != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await _context.RefreshSessions.AddAsync(
            replacement,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task<bool> TryRevokeAsync(
        string tokenHash,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        DateTime? revokedAtUtc = nowUtc;

        int affectedRows = await _context.RefreshSessions
            .Where(session =>
                session.TokenHash == tokenHash &&
                session.RevokedAtUtc == null &&
                session.ExpiresAtUtc > nowUtc)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    session => session.RevokedAtUtc,
                    session => revokedAtUtc),
                cancellationToken);

        return affectedRows == 1;
    }
}
