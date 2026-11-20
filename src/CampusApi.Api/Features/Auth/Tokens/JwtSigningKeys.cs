using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CampusApi.Api.Features.Auth.Tokens;

public class JwtSigningKeys
{
    private JwtSigningKeys(SymmetricSecurityKey current, IReadOnlyList<SymmetricSecurityKey> validationKeys)
    {
        Current = current;
        ValidationKeys = validationKeys;
    }

    public SymmetricSecurityKey Current { get; }

    public IReadOnlyList<SymmetricSecurityKey> ValidationKeys { get; }

    public static JwtSigningKeys Create(JwtOptions options, bool isDevelopment)
    {
        JwtKeyRules.Validate(options.SigningKey, isDevelopment, "Jwt:SigningKey");

        var current = CreateKey(options.SigningKey);

        if (string.IsNullOrWhiteSpace(options.PreviousSigningKey))
        {
            return new JwtSigningKeys(current, [current]);
        }

        JwtKeyRules.Validate(options.PreviousSigningKey, isDevelopment, "Jwt:PreviousSigningKey");

        if (options.PreviousSigningKey == options.SigningKey)
        {
            throw new InvalidOperationException("'Jwt:PreviousSigningKey' must differ from 'Jwt:SigningKey'.");
        }

        return new JwtSigningKeys(current, [current, CreateKey(options.PreviousSigningKey)]);
    }

    private static SymmetricSecurityKey CreateKey(string signingKey)
    {
        var bytes = Encoding.UTF8.GetBytes(signingKey);

        return new SymmetricSecurityKey(bytes) { KeyId = Base64Url.EncodeToString(SHA256.HashData(bytes).AsSpan(0, 8)) };
    }
}
