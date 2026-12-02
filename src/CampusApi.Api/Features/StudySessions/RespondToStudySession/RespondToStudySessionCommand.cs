using CampusApi.Api.Common.Cqrs;
using CampusApi.Data.Enums.Calendar;
using MediatR;

namespace CampusApi.Api.Features.StudySessions.RespondToStudySession;

public record RespondToStudySessionCommand(Guid SessionId, RsvpStatusEnum Status) : ICommand<Unit>;
