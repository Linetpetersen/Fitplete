using System.Net.Mail;

namespace Fitplete.Domain.Account;

public sealed class User
{
    public Guid Id { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateOnly BirthDate { get; private set; }
    public string? Gender { get; private set; }
    public decimal? HeightCm { get; private set; }
    public decimal? WeightKg { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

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

        if (heightCm is <= 0)
            throw new ArgumentException("Height must be greater than zero.", nameof(heightCm));

        if (weightKg is <= 0)
            throw new ArgumentException("Weight must be greater than zero.", nameof(weightKg));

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
