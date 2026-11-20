using System.Text;

namespace CampusApi.Api.Features.Auth.Tokens;

public static class JwtKeyRules
{
    // HS256 is only as strong as its key, and a short one can be guessed offline from a single token.
    public const int MinSigningKeyBytes = 32;

    private const int MinDistinctCharacters = 12;

    private static readonly string[] Placeholders = ["changeme", "change-me", "change_me", "password", "secret", "example", "placeholder", "default"];

    public static void Validate(string? signingKey, bool isDevelopment, string setting = "Jwt:SigningKey")
    {
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            throw new InvalidOperationException($"'{setting}' is not configured.");
        }

        if (Encoding.UTF8.GetByteCount(signingKey) < MinSigningKeyBytes)
        {
            throw new InvalidOperationException($"'{setting}' must be at least {MinSigningKeyBytes} bytes long.");
        }

        if (isDevelopment)
        {
            return;
        }

        if (signingKey.Distinct().Count() < MinDistinctCharacters
            || Placeholders.Any(x => signingKey.Contains(x, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"'{setting}' looks like a placeholder. Use a random key, for example from 'openssl rand -base64 48'.");
        }
    }
}
