using Fitplete.Application.Account.DTOs;
using Fitplete.Application.Account.Interfaces;
using Fitplete.Application.Account.Exceptions;
using Fitplete.Domain.Account;

namespace Fitplete.Application.Account.Services;

public sealed class AccountService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _passwordHasher;
    private readonly TimeProvider _time;

    public AccountService(IUserRepository users, IPasswordHasher passwordHasher, TimeProvider? timeProvider = null)
    {
        _users = users;
        _passwordHasher = passwordHasher;
        _time = timeProvider ?? TimeProvider.System;
    }

    public async Task<UserResponse> RegisterAsync(
        RegisterUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePassword(request.Password);

        string normalizedEmail = NormalizeEmail(request.Email);
        if (await _users.GetByEmailAsync(normalizedEmail, cancellationToken) is not null)
            throw new InvalidOperationException("Email is already registered.");

        string passwordHash = _passwordHasher.HashPassword(request.Password);
        var user = new User(
            request.UserName,
            request.Email,
            passwordHash,
            request.BirthDate,
            request.Gender,
            request.HeightCm,
            request.WeightKg);

        await _users.AddAsync(user, cancellationToken);
        return ToResponse(user);
    }

    public async Task<UserResponse> LoginAsync(
        LoginUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string normalizedEmail = NormalizeEmail(request.Email);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            User? user = await _users.GetByEmailAsync(normalizedEmail, cancellationToken);
            if (user is null) throw new UnauthorizedAccessException("Invalid email or password.");
            DateTime nowUtc = _time.GetUtcNow().UtcDateTime;
            if (user.IsLoginLocked(nowUtc)) throw new LoginLockedException(user.LoginLockedUntilUtc!.Value, nowUtc);

            int revision = user.LoginRevision;
            string passwordHash = user.PasswordHash;
            bool valid = !string.IsNullOrEmpty(request.Password) && _passwordHasher.VerifyPassword(passwordHash, request.Password);
            if (valid) user.RecordSuccessfulLogin(nowUtc);
            else user.RecordFailedLogin(nowUtc);

            // Concurrent requests must re-read the current lock and password before they can issue a session.
            if (!await _users.TrySaveLoginStateAsync(user, revision, passwordHash, normalizedEmail, cancellationToken)) continue;
            if (user.IsLoginLocked(nowUtc)) throw new LoginLockedException(user.LoginLockedUntilUtc!.Value, nowUtc);
            if (!valid) throw new UnauthorizedAccessException("Invalid email or password.");

            return ToResponse(user);
        }
    }

    public async Task<UserResponse?> GetProfileAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        User? user = await _users.GetByIdAsync(userId, cancellationToken);
        return user is null ? null : ToResponse(user);
    }

    public async Task<UserResponse> UpdateProfileAsync(
        Guid userId,
        UpdateUserRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        User user = await GetRequiredUserAsync(userId, cancellationToken);

        string normalizedEmail = NormalizeEmail(request.Email);
        if (!string.Equals(user.Email, normalizedEmail, StringComparison.Ordinal))
        {
            if (await _users.GetByEmailAsync(normalizedEmail, cancellationToken) is not null)
                throw new InvalidOperationException("Email is already registered.");
        }

        user.UpdateDetails(request.UserName, request.Email, request.BirthDate,
            request.Gender, request.HeightCm, request.WeightKg);

        await _users.UpdateAsync(user, cancellationToken);
        return ToResponse(user);
    }

    public async Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        User user = await GetRequiredUserAsync(userId, cancellationToken);

        if (string.IsNullOrEmpty(request.CurrentPassword) ||
            !_passwordHasher.VerifyPassword(user.PasswordHash, request.CurrentPassword))
        {
            throw new UnauthorizedAccessException("Current password is incorrect.");
        }

        ValidatePassword(request.NewPassword);
        await _users.ChangePasswordAndRevokeSessionsAsync(user.Id, user.PasswordHash,
            _passwordHasher.HashPassword(request.NewPassword), DateTime.UtcNow, cancellationToken);
    }

    public async Task DeleteAccountAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        User user = await GetRequiredUserAsync(userId, cancellationToken);
        await _users.DeleteAsync(user, cancellationToken);
    }

    private async Task<User> GetRequiredUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _users.GetByIdAsync(userId, cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");
    }

    private static string NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));

        return email.Trim().ToLowerInvariant();
    }

    private static void ValidatePassword(string? password)
    {
        if (password is null || password.Length is < 12 or > 128)
            throw new ArgumentException("Password must be between 12 and 128 characters.", nameof(password));
    }

    private static UserResponse ToResponse(User user) => new(
        user.Id,
        user.UserName,
        user.Email,
        user.BirthDate,
        user.Gender,
        user.HeightCm,
        user.WeightKg,
        user.CreatedAtUtc);
}
