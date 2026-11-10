using CampusApi.Api.Common.Security;

namespace CampusApi.UnitTests.Security;

public class TokenHasherTests
{
    [Fact]
    public void Generates_a_different_token_each_time()
    {
        var tokens = Enumerable.Range(0, 100).Select(_ => TokenHasher.Generate()).ToHashSet();

        Assert.Equal(100, tokens.Count);
    }

    [Fact]
    public void Generated_tokens_are_safe_to_put_in_a_url()
    {
        var token = TokenHasher.Generate();

        Assert.Matches("^[A-Za-z0-9_-]+$", token);
        Assert.True(token.Length >= 43);
    }

    [Fact]
    public void The_hash_is_stable_and_hex_encoded()
    {
        var hash = TokenHasher.Hash("token");

        Assert.Equal(hash, TokenHasher.Hash("token"));
        Assert.Matches("^[0-9A-F]{64}$", hash);
    }

    [Fact]
    public void Different_tokens_have_different_hashes()
    {
        Assert.NotEqual(TokenHasher.Hash("one"), TokenHasher.Hash("two"));
    }

    [Fact]
    public void The_hash_does_not_contain_the_token()
    {
        Assert.DoesNotContain("secret-token", TokenHasher.Hash("secret-token"), StringComparison.OrdinalIgnoreCase);
    }
}
