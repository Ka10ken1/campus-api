using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Validation;

namespace CampusApi.Api.Features.StudySessions.Shared;

public static class StudySessionRules
{
    public record ValidatedSession(string Title, string? Location, string? OnlineUrl, DateTimeOffset StartsAt, DateTimeOffset EndsAt);

    public static ValidatedSession Validate(string? title, string? location, string? onlineUrl, DateTimeOffset startsAt, DateTimeOffset endsAt, DateTimeOffset now)
    {
        var normalizedTitle = TextRules.Required(title, "Title", StudySessionLimits.TitleMaxLength);
        var normalizedLocation = TextRules.Optional(location, "Location", StudySessionLimits.LocationMaxLength);

        var normalizedUrl = string.IsNullOrWhiteSpace(onlineUrl) ? null : onlineUrl.Trim();

        if (normalizedUrl is not null)
        {
            if (normalizedUrl.Length > StudySessionLimits.OnlineUrlMaxLength
                || !Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
                || !string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new BadRequestException("The online link must be a valid https URL.");
            }
        }

        if (normalizedLocation is null && normalizedUrl is null)
        {
            throw new BadRequestException("Add a location or an online link.");
        }

        var start = startsAt.ToUniversalTime();
        var end = endsAt.ToUniversalTime();

        if (start <= now)
        {
            throw new BadRequestException("The session must start in the future.");
        }

        if (end <= start)
        {
            throw new BadRequestException("The end must be after the start.");
        }

        if (end - start > StudySessionLimits.MaxDuration)
        {
            throw new BadRequestException($"A session can last at most {StudySessionLimits.MaxDuration.TotalHours} hours.");
        }

        return new ValidatedSession(normalizedTitle, normalizedLocation, normalizedUrl, start, end);
    }
}
