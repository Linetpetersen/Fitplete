using System.Net.Mail;

namespace Fitplete.Domain.Account;

public sealed class User
{
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LoginLockDuration = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan FailedLoginWindow = TimeSpan.FromMinutes(15);
    public Guid Id { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateOnly BirthDate { get; private set; }
    public string? Gender { get; private set; }
    public decimal? HeightCm { get; private set; }
    public decimal? WeightKg { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTime? FailedLoginWindowStartedAtUtc { get; private set; }
    public DateTime? LoginLockedUntilUtc { get; private set; }
    public int LoginRevision { get; private set; }

    private User() { }

    public User(
        string userName,
        string email,
        string passwordHash,
        DateOnly birthDate,
        string? gender,
        decimal? heightCm,
        decimal? weightKg)
    {
        Id = Guid.NewGuid();
        CreatedAtUtc = DateTime.UtcNow;
        UpdateDetails(userName, email, birthDate, gender, heightCm, weightKg);
        ChangePasswordHash(passwordHash);
    }

    public void UpdateDetails(
        string userName,
        string email,
        DateOnly birthDate,
        string? gender,
        decimal? heightCm,
        decimal? weightKg)
    {
        string cleanEmail = NormalizeAndValidateEmail(email);

        if (string.IsNullOrWhiteSpace(userName) ||
            userName.Trim().Length is < 3 or > 50)
        {
            throw new ArgumentException("Username must be between 3 and 50 characters.", nameof(userName));
        }

        if (birthDate == default || birthDate > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new ArgumentException("Birth date must be a valid date in the past or today.", nameof(birthDate));

        ValidateMeasurement(heightCm, "Højde", "cm", nameof(heightCm));
        ValidateMeasurement(weightKg, "Vægt", "kg", nameof(weightKg));

        string? cleanGender = string.IsNullOrWhiteSpace(gender) ? null : gender.Trim();
        if (cleanGender?.Length > 50)
            throw new ArgumentException("Gender cannot exceed 50 characters.", nameof(gender));

        UserName = userName.Trim();
        Email = cleanEmail;
        BirthDate = birthDate;
        Gender = cleanGender;
        HeightCm = heightCm;
        WeightKg = weightKg;
    }

    public void ChangePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash cannot be empty.", nameof(passwordHash));

        PasswordHash = passwordHash;
    }

    public bool IsLoginLocked(DateTime nowUtc) => LoginLockedUntilUtc > nowUtc;

    public void RecordFailedLogin(DateTime nowUtc)
    {
        // Requests made while locked cannot count as attempts or extend the lock.
        if (IsLoginLocked(nowUtc)) return;
        if (LoginLockedUntilUtc.HasValue || FailedLoginWindowStartedAtUtc is null ||
            nowUtc >= FailedLoginWindowStartedAtUtc.Value.Add(FailedLoginWindow))
        {
            FailedLoginCount = 0;
            FailedLoginWindowStartedAtUtc = nowUtc;
            LoginLockedUntilUtc = null;
        }
        FailedLoginCount++;
        if (FailedLoginCount >= MaxFailedLogins) LoginLockedUntilUtc = nowUtc.Add(LoginLockDuration);
        LoginRevision++;
    }

    public void RecordSuccessfulLogin(DateTime nowUtc)
    {
        if (IsLoginLocked(nowUtc)) throw new InvalidOperationException("Login is temporarily locked.");
        FailedLoginCount = 0;
        FailedLoginWindowStartedAtUtc = null;
        LoginLockedUntilUtc = null;
        LoginRevision++;
    }

    private static void ValidateMeasurement(decimal? value, string label, string unit, string parameterName)
    {
        if (value.HasValue && (value.Value is < 0.01m or > 9999.99m || decimal.Round(value.Value, 2) != value.Value))
            throw new ArgumentException($"{label} skal være mellem 0,01 og 9999,99 {unit} og må højst have to decimaler.", parameterName);
    }

    private static string NormalizeAndValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));

        string normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > 254 ||
            !MailAddress.TryCreate(normalized, out var parsed) ||
            !string.Equals(parsed.Address, normalized, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Email address is invalid.", nameof(email));
        }

        return normalized;
    }
}
