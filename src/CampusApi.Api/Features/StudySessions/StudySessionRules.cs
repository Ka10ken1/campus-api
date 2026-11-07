using CampusApi.Api.Common.Exceptions;

namespace CampusApi.Api.Features.StudySessions;

public static class StudySessionRules
{
    public record ValidatedSession(string Title, string? Location, string? OnlineUrl, DateTimeOffset StartsAt, DateTimeOffset EndsAt);

    public static ValidatedSession Validate(string? title, string? location, string? onlineUrl, DateTimeOffset startsAt, DateTimeOffset endsAt, DateTimeOffset now)
    {
        var normalizedTitle = title?.Trim();

        if (string.IsNullOrEmpty(normalizedTitle))
        {
            throw new BadRequestException("Title can't be empty.");
        }

        if (normalizedTitle.Length > StudySessionLimits.TitleMaxLength)
        {
            throw new BadRequestException($"Title must be at most {StudySessionLimits.TitleMaxLength} characters.");
        }

        var normalizedLocation = string.IsNullOrWhiteSpace(location) ? null : location.Trim();

        if (normalizedLocation?.Length > StudySessionLimits.LocationMaxLength)
        {
            throw new BadRequestException($"Location must be at most {StudySessionLimits.LocationMaxLength} characters.");
        }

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
