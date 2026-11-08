using Fitplete.Infrastructure.Security;

namespace Fitplete.Tests.Account;

[TestFixture]
public sealed class IdentityPasswordHasherTests
{
    [Test]
    public void HashPassword_DoesNotStorePlaintext()
    {
        var hasher = new IdentityPasswordHasher();
        string hash = hasher.HashPassword("ExamplePassword123!");

        Assert.That(hash, Is.Not.EqualTo("ExamplePassword123!"));
        Assert.That(hasher.VerifyPassword(hash, "ExamplePassword123!"), Is.True);
    }

    [Test]
    public void VerifyPassword_RejectsIncorrectPassword()
    {
        var hasher = new IdentityPasswordHasher();
        string hash = hasher.HashPassword("ExamplePassword123!");

        Assert.That(hasher.VerifyPassword(hash, "WrongPassword123!"), Is.False);
    }

    [Test]
    public void HashPassword_UsesDifferentSalt()
    {
        var hasher = new IdentityPasswordHasher();
        string first = hasher.HashPassword("ExamplePassword123!");
        string second = hasher.HashPassword("ExamplePassword123!");

        Assert.That(first, Is.Not.EqualTo(second));
    }
}
