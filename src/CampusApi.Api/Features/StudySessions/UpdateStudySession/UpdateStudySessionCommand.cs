using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudySessions.UpdateStudySession;

public record UpdateStudySessionCommand(
    Guid SessionId,
    string? Title,
    string? Location,
    string? OnlineUrl,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt) : ICommand<Unit>;
