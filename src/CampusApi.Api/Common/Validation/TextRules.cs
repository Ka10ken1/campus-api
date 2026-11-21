using CampusApi.Api.Common.Exceptions;

namespace CampusApi.Api.Common.Validation;

public static class TextRules
{
    public static string Required(string? value, string name, int maxLength)
    {
        var normalized = value?.Trim();

        if (string.IsNullOrEmpty(normalized))
        {
            throw new BadRequestException($"{name} can't be empty.");
        }

        if (normalized.Length > maxLength)
        {
            throw new BadRequestException($"{name} must be at most {maxLength} characters.");
        }

        return normalized;
    }

    public static string? Optional(string? value, string name, int maxLength)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        if (normalized?.Length > maxLength)
        {
            throw new BadRequestException($"{name} must be at most {maxLength} characters.");
        }

        return normalized;
    }

    public static string? OptionalUrl(string? value, string name, int maxLength)
    {
        var normalized = Optional(value, name, maxLength);

        if (normalized is not null
            && (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)))
        {
            throw new BadRequestException($"{name} must be a web link starting with http:// or https://.");
        }

        return normalized;
    }
}
