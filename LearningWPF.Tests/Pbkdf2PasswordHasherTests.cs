using LearningWPF.Data.Security;

namespace LearningWPF.Tests;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new(iterations: 10_000);

    [Fact]
    public void Hash_GeneratesUniqueSaltPerCall_AndVerifiesCorrectPassword()
    {
        var hash1 = _hasher.Hash("SuperSecret123!");
        var hash2 = _hasher.Hash("SuperSecret123!");

        Assert.NotEqual(hash1, hash2);
        Assert.DoesNotContain("SuperSecret123!", hash1, StringComparison.Ordinal);
        Assert.True(_hasher.Verify("SuperSecret123!", hash1));
        Assert.True(_hasher.Verify("SuperSecret123!", hash2));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForWrongPassword()
    {
        var hash = _hasher.Hash("CorrectPassword");

        Assert.False(_hasher.Verify("WrongPassword", hash));
        Assert.False(_hasher.Verify("correctpassword", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Hash_Throws_WhenPasswordIsEmptyOrWhitespace(string invalidPassword)
    {
        Assert.Throws<ArgumentException>(() => _hasher.Hash(invalidPassword));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-valid-hash")]
    [InlineData("v2$10000$YWJj$ZGVm")]
    [InlineData("v1$abc$YWJj$ZGVm")]
    [InlineData("v1$10000$!!!$ZGVm")]
    public void Verify_ReturnsFalse_ForMalformedStoredHash(string malformedHash)
    {
        Assert.False(_hasher.Verify("anyPassword", malformedHash));
    }
}
