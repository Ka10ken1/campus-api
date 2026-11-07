using CampusApi.Api.Common.Messaging;
using CampusApi.Data.Enums;
using MediatR;

namespace CampusApi.Api.Features.StudySessions.RespondToStudySession;

public record RespondToStudySessionCommand(Guid SessionId, RsvpStatus Status) : ICommand<Unit>;
