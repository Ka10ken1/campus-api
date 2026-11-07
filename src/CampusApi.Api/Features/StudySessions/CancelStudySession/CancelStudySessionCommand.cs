using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.StudySessions.CancelStudySession;

public record CancelStudySessionCommand(Guid SessionId) : ICommand<Unit>;
