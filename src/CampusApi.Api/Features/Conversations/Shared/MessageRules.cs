using CampusApi.Api.Common.Validation;

namespace CampusApi.Api.Features.Conversations.Shared;

public static class MessageRules
{
    public static string NormalizeBody(string? body, bool allowEmpty = false) =>
        allowEmpty
            ? TextRules.Optional(body, "Message", MessageLimits.BodyMaxLength) ?? string.Empty
            : TextRules.Required(body, "Message", MessageLimits.BodyMaxLength);
}
