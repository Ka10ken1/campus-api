using CampusApi.Api.Features.UniversityEmails.Shared;

namespace CampusApi.UnitTests.Security;

public class VerificationCodeTests
{
    [Fact]
    public void Generates_a_six_digit_numeric_code()
    {
        for (var i = 0; i < 200; i++)
        {
            var code = VerificationCode.Generate();

            Assert.Equal(VerificationCode.Length, code.Length);
            Assert.All(code, character => Assert.True(char.IsAsciiDigit(character)));
        }
    }

    [Fact]
    public void The_hash_is_stable_for_the_same_owner_and_code()
    {
        var owner = Guid.NewGuid();

        Assert.Equal(VerificationCode.Hash(owner, "123456"), VerificationCode.Hash(owner, "123456"));
    }

    [Fact]
    public void The_hash_depends_on_the_owner()
    {
        Assert.NotEqual(VerificationCode.Hash(Guid.NewGuid(), "123456"), VerificationCode.Hash(Guid.NewGuid(), "123456"));
    }

    [Fact]
    public void The_hash_never_contains_the_code()
    {
        Assert.DoesNotContain("123456", VerificationCode.Hash(Guid.NewGuid(), "123456"));
    }

    [Fact]
    public void Matches_the_right_code_for_the_owner()
    {
        var owner = Guid.NewGuid();
        var hash = VerificationCode.Hash(owner, "123456");

        Assert.True(VerificationCode.Matches(hash, owner, "123456"));
    }

    [Fact]
    public void Rejects_a_wrong_code()
    {
        var owner = Guid.NewGuid();
        var hash = VerificationCode.Hash(owner, "123456");

        Assert.False(VerificationCode.Matches(hash, owner, "654321"));
    }

    [Fact]
    public void Rejects_the_right_code_for_another_owner()
    {
        var hash = VerificationCode.Hash(Guid.NewGuid(), "123456");

        Assert.False(VerificationCode.Matches(hash, Guid.NewGuid(), "123456"));
    }
}
