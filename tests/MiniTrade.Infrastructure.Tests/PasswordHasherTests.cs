using MiniTrade.Infrastructure.Security;

namespace MiniTrade.Infrastructure.Tests;

public sealed class PasswordHasherTests
{
    [Fact]
    public void HashAndVerify_ValidPasswordReturnsTrue_WrongPasswordReturnsFalse()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var (hash1, salt1) = hasher.HashPassword("MySecret123");
        var (hash2, salt2) = hasher.HashPassword("MySecret123");

        Assert.NotEqual(salt1, salt2);
        Assert.NotEqual(hash1, hash2);
        Assert.True(hasher.VerifyPassword("MySecret123", hash1, salt1));
        Assert.False(hasher.VerifyPassword("WrongPass123", hash1, salt1));
        Assert.False(hasher.VerifyPassword("MySecret123", "not-base64!", "not-base64!"));
    }
}
