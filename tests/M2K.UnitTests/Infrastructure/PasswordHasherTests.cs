using Foundation.Access.Options;
using Foundation.Access.Security;

namespace M2K.UnitTests.Infrastructure;

public class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new(new AccessModuleOptions
    {
        PasswordMinLength = 8,
        RequireUppercaseInPassword = true,
        RequireLowercaseInPassword = true,
        RequireDigitInPassword = true,
        PasswordHashIterations = 10_000 // lower iterations for fast unit tests
    });

    [Fact]
    public void HashPassword_And_Verify_WithValidPassword_ReturnsSuccess()
    {
        var raw = "StrongPassword123";
        var credential = _hasher.HashPassword(raw);

        Assert.NotEmpty(credential.HashBase64);
        Assert.NotEmpty(credential.SaltBase64);

        var result = _hasher.Verify(raw, credential);
        Assert.True(result.IsSuccess);
        Assert.False(result.NeedsRehash);
    }

    [Fact]
    public void Verify_WithIncorrectPassword_ReturnsFalse()
    {
        var raw = "StrongPassword123";
        var credential = _hasher.HashPassword(raw);

        var result = _hasher.Verify("WrongPassword999", credential);
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void HashPassword_EnforcesPolicyRules()
    {
        // Too short
        Assert.ThrowsAny<ArgumentException>(() => _hasher.HashPassword("Short1"));

        // Missing digit
        Assert.ThrowsAny<ArgumentException>(() => _hasher.HashPassword("NoDigitsHere"));

        // Missing uppercase
        Assert.ThrowsAny<ArgumentException>(() => _hasher.HashPassword("lowercase123"));
    }
}
