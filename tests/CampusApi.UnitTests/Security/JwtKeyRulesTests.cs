using CampusApi.Api.Features.Auth.Tokens;

namespace CampusApi.UnitTests.Security;

public class JwtKeyRulesTests
{
    private const string StrongKey = "q8Zr2vN5xYb7LmP0aTkWc3HdJf6GuE9sRiVoXnA4Bt1=";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_key_everywhere(string? key)
    {
        Assert.Throws<InvalidOperationException>(() => JwtKeyRules.Validate(key, isDevelopment: true));
        Assert.Throws<InvalidOperationException>(() => JwtKeyRules.Validate(key, isDevelopment: false));
    }

    [Fact]
    public void Rejects_a_key_shorter_than_32_bytes_everywhere()
    {
        var shortKey = new string('k', JwtKeyRules.MinSigningKeyBytes - 1);

        Assert.Throws<InvalidOperationException>(() => JwtKeyRules.Validate(shortKey, isDevelopment: true));
        Assert.Throws<InvalidOperationException>(() => JwtKeyRules.Validate(shortKey, isDevelopment: false));
    }

    [Fact]
    public void Counts_bytes_not_characters()
    {
        var key = new string('é', 16);

        JwtKeyRules.Validate(key, isDevelopment: true);
    }

    [Fact]
    public void Accepts_a_strong_random_key_everywhere()
    {
        JwtKeyRules.Validate(StrongKey, isDevelopment: true);
        JwtKeyRules.Validate(StrongKey, isDevelopment: false);
    }

    [Theory]
    [InlineData("change-me-change-me-change-me-change-me-1234")]
    [InlineData("ThisIsMySecretSigningKeyForTheApi0123456789")]
    [InlineData("password-password-password-password-1234567")]
    public void Rejects_placeholder_keys_outside_development(string key)
    {
        Assert.Throws<InvalidOperationException>(() => JwtKeyRules.Validate(key, isDevelopment: false));
    }

    [Fact]
    public void Rejects_a_key_with_too_few_distinct_characters_outside_development()
    {
        Assert.Throws<InvalidOperationException>(() => JwtKeyRules.Validate(new string('a', 64), isDevelopment: false));
    }

    [Fact]
    public void Allows_placeholder_keys_in_development()
    {
        JwtKeyRules.Validate("change-me-change-me-change-me-change-me-1234", isDevelopment: true);
    }
}
