using System.Security.Claims;
using CampusApi.Api.Features.Auth.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CampusApi.UnitTests.Security;

public class JwtSigningKeysTests
{
    private const string OldKey = "q8Zr2vN5xYb7LmP0aTkWc3HdJf6GuE9sRiVoXnA4Bt1=";
    private const string NewKey = "Hn3kVb8QzR1wYt6PmX0cLs5DfJ9gUe2AoKi7NrB4Wa+=";

    [Fact]
    public void Validates_with_the_current_key_only_when_there_is_no_previous_key()
    {
        var keys = JwtSigningKeys.Create(Options(NewKey, previous: null), isDevelopment: false);

        Assert.Same(keys.Current, Assert.Single(keys.ValidationKeys));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Treats_an_empty_previous_key_as_none(string previous)
    {
        var keys = JwtSigningKeys.Create(Options(NewKey, previous), isDevelopment: false);

        Assert.Single(keys.ValidationKeys);
    }

    [Fact]
    public void Gives_each_key_a_stable_id_that_does_not_reveal_it()
    {
        var first = JwtSigningKeys.Create(Options(NewKey, OldKey), isDevelopment: false);
        var second = JwtSigningKeys.Create(Options(NewKey, OldKey), isDevelopment: false);

        Assert.Equal(first.Current.KeyId, second.Current.KeyId);
        Assert.NotEqual(first.ValidationKeys[0].KeyId, first.ValidationKeys[1].KeyId);
        Assert.DoesNotContain(first.Current.KeyId, NewKey);
    }

    [Fact]
    public async Task A_token_signed_with_the_previous_key_is_still_accepted_after_rotation()
    {
        var before = JwtSigningKeys.Create(Options(OldKey, previous: null), isDevelopment: false);
        var after = JwtSigningKeys.Create(Options(NewKey, OldKey), isDevelopment: false);

        var result = await ValidateAsync(CreateToken(before.Current), after);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task A_token_signed_with_a_retired_key_is_rejected()
    {
        var before = JwtSigningKeys.Create(Options(OldKey, previous: null), isDevelopment: false);
        var retired = JwtSigningKeys.Create(Options(NewKey, previous: null), isDevelopment: false);

        var result = await ValidateAsync(CreateToken(before.Current), retired);

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task New_tokens_are_signed_with_the_current_key_and_name_it()
    {
        var keys = JwtSigningKeys.Create(Options(NewKey, OldKey), isDevelopment: false);

        var token = CreateToken(keys.Current);

        Assert.Equal(keys.Current.KeyId, new JsonWebToken(token).Kid);
        Assert.True((await ValidateAsync(token, JwtSigningKeys.Create(Options(NewKey, previous: null), isDevelopment: false))).IsValid);
    }

    [Fact]
    public void Rejects_a_previous_key_equal_to_the_current_one()
    {
        Assert.Throws<InvalidOperationException>(() => JwtSigningKeys.Create(Options(NewKey, NewKey), isDevelopment: false));
    }

    [Fact]
    public void Applies_the_key_rules_to_the_previous_key()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => JwtSigningKeys.Create(Options(NewKey, "too-short"), isDevelopment: false));

        Assert.Contains("Jwt:PreviousSigningKey", exception.Message);
    }

    private static JwtOptions Options(string current, string? previous) => new()
    {
        Issuer = "campus-api",
        Audience = "campus-app",
        SigningKey = current,
        PreviousSigningKey = previous
    };

    private static string CreateToken(SecurityKey key) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())]),
        Issuer = "campus-api",
        Audience = "campus-app",
        Expires = DateTime.UtcNow.AddMinutes(15),
        SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
    });

    private static Task<TokenValidationResult> ValidateAsync(string token, JwtSigningKeys keys) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = "campus-api",
            ValidAudience = "campus-app",
            IssuerSigningKeys = keys.ValidationKeys
        });
}
