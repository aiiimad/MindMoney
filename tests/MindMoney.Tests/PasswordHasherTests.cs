using MindMoney.Core.Security;

namespace MindMoney.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_uses_the_documented_pbkdf2_format_and_never_contains_the_password()
    {
        var hash = PasswordHasher.Hash("CorrectHorse1", iterations: 10_000);

        Assert.StartsWith("pbkdf2-sha256$10000$", hash);
        Assert.DoesNotContain("CorrectHorse1", hash, StringComparison.Ordinal);
        Assert.Equal(4, hash.Split('$').Length);
    }

    [Fact]
    public void Hash_generates_a_new_salt_for_every_password()
    {
        var first = PasswordHasher.Hash("SamePassword1", iterations: 10_000);
        var second = PasswordHasher.Hash("SamePassword1", iterations: 10_000);

        Assert.NotEqual(first, second);
        Assert.True(PasswordHasher.Verify("SamePassword1", first));
        Assert.True(PasswordHasher.Verify("SamePassword1", second));
    }

    [Fact]
    public void Verify_accepts_the_right_password_and_rejects_everything_else()
    {
        var hash = PasswordHasher.Hash("S3curePass", iterations: 10_000);

        Assert.True(PasswordHasher.Verify("S3curePass", hash));
        Assert.False(PasswordHasher.Verify("s3curepass", hash));
        Assert.False(PasswordHasher.Verify("wrong", hash));
        Assert.False(PasswordHasher.Verify("S3curePass", null));
        Assert.False(PasswordHasher.Verify("", hash));
    }

    [Theory]
    [InlineData("not-a-hash")]
    [InlineData("pbkdf2-sha256$abc$salt$key")]
    [InlineData("pbkdf2-sha256$1000$not-base64$also-not-base64")]
    [InlineData("md5$1000$c2FsdA==$a2V5")]
    public void Verify_returns_false_for_malformed_hashes(string hash)
    {
        Assert.False(PasswordHasher.Verify("Password1", hash));
    }
}
