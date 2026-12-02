using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.StudySessions.CancelStudySession;

public record CancelStudySessionCommand(Guid SessionId) : ICommand<Unit>;
