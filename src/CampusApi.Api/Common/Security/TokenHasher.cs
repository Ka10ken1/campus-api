using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace CampusApi.Api.Common.Security;

public static class TokenHasher
{
    public static string Generate()
    {
        return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
    }

    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
