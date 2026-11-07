namespace CampusApi.Api.Features.StudySessions.Dtos;

public record UpdateStudySessionRequest(
    string? Title,
    string? Location,
    string? OnlineUrl,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
