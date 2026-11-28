using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Policies;

public static class PolicySlugs
{
    public static string For(PolicyType type) => type switch
    {
        PolicyType.PrivacyPolicy => "privacy-policy",
        PolicyType.TermsOfService => "terms-of-service",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static string TitleFor(PolicyType type) => type switch
    {
        PolicyType.PrivacyPolicy => "Privacy Policy",
        PolicyType.TermsOfService => "Terms of Service",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    public static bool TryParse(string slug, out PolicyType type)
    {
        foreach (var candidate in Enum.GetValues<PolicyType>())
        {
            if (string.Equals(For(candidate), slug, StringComparison.OrdinalIgnoreCase))
            {
                type = candidate;

                return true;
            }
        }

        type = default;

        return false;
    }
}
