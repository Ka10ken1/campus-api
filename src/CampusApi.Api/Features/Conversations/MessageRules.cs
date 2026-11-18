using CampusApi.Api.Common.Exceptions;

namespace CampusApi.Api.Features.Conversations;

public static class MessageRules
{
    public static string NormalizeBody(string? body, bool allowEmpty = false)
    {
        var normalized = body?.Trim();

        if (string.IsNullOrEmpty(normalized) && allowEmpty)
        {
            return string.Empty;
        }

        if (string.IsNullOrEmpty(normalized))
        {
            throw new BadRequestException("Message can't be empty.");
        }

        if (normalized.Length > MessageLimits.BodyMaxLength)
        {
            throw new BadRequestException($"Message must be at most {MessageLimits.BodyMaxLength} characters.");
        }

        return normalized;
    }
}
