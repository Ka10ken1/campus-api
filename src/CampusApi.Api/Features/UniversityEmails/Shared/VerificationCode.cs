using System.Security.Cryptography;
using System.Text;

namespace CampusApi.Api.Features.UniversityEmails.Shared;

public static class VerificationCode
{
    public const int Length = 6;

    public static string Generate()
    {
        return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    }

    public static string Hash(Guid ownerId, string code)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{ownerId:N}:{code}")));
    }

    public static bool Matches(string expectedHash, Guid ownerId, string code)
    {
        var actual = Encoding.UTF8.GetBytes(Hash(ownerId, code));
        var expected = Encoding.UTF8.GetBytes(expectedHash);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
