using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudySessions.Dtos;

namespace CampusApi.Api.Features.StudySessions.GetStudySessionInvitations;

public record GetStudySessionInvitationsQuery : IQuery<List<StudySessionResponse>>;
