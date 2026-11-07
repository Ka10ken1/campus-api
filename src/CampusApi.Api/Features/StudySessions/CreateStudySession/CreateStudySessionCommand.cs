using CampusApi.Api.Common.Messaging;

namespace CampusApi.Api.Features.StudySessions.CreateStudySession;

public record CreateStudySessionCommand(
    Guid ConversationId,
    string? Title,
    string? Location,
    string? OnlineUrl,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    List<Guid>? InviteeIds) : ICommand<Guid>;
