using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.StudySessions.UpdateStudySession;

public record UpdateStudySessionCommand(
    Guid SessionId,
    string? Title,
    string? Location,
    string? OnlineUrl,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt) : ICommand<Unit>;
