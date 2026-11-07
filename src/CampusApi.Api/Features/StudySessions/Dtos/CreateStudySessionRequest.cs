namespace CampusApi.Api.Features.StudySessions.Dtos;

public record CreateStudySessionRequest(
    Guid ConversationId,
    string? Title,
    string? Location,
    string? OnlineUrl,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    List<Guid>? InviteeIds);
