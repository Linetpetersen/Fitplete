namespace Fitplete.Application.Account.Exceptions;

public sealed class LoginLockedException(DateTime lockedUntilUtc, DateTime nowUtc)
    : Exception("For mange forkerte loginforsøg. Login er midlertidigt låst. Prøv igen, når ventetiden er udløbet.")
{
    public int RetryAfterSeconds { get; } = Math.Max(1, (int)Math.Ceiling((lockedUntilUtc - nowUtc).TotalSeconds));
}
