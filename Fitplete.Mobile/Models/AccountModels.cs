using System.ComponentModel.DataAnnotations;
using System.Net;

namespace Fitplete.Mobile.Models;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Brugernavn mangler.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Brugernavn skal være mellem 3 og 50 tegn.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-mail mangler.")]
    [EmailAddress(ErrorMessage = "Indtast en gyldig e-mail.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adgangskode mangler.")]
    [StringLength(128, MinimumLength = 12, ErrorMessage = "Adgangskoden skal være mellem 12 og 128 tegn.")]
    public string Password { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; } = new(2000, 1, 1);
    public string? Gender { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "E-mail mangler.")]
    [EmailAddress(ErrorMessage = "Indtast en gyldig e-mail.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adgangskode mangler.")]
    public string Password { get; set; } = string.Empty;
}

public sealed class UpdateProfileRequest
{
    [Required(ErrorMessage = "Brugernavn mangler.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Brugernavn skal være mellem 3 og 50 tegn.")]
    public string UserName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public DateOnly BirthDate { get; set; }
    public string? Gender { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 12, ErrorMessage = "Adgangskoden skal være mellem 12 og 128 tegn.")]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class UserProfile
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public string? Gender { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
}

public sealed class LoginSessionResponse
{
    public UserProfile User { get; set; } = new();
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}

public sealed class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

public sealed class ApiProblem
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}

public sealed class ApiRequestException : Exception
{
    public HttpStatusCode StatusCode { get; }

    public ApiRequestException(HttpStatusCode statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }
}
