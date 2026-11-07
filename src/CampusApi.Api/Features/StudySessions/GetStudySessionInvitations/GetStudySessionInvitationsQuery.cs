using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudySessions.Dtos;

namespace CampusApi.Api.Features.StudySessions.GetStudySessionInvitations;

public record GetStudySessionInvitationsQuery : IQuery<List<StudySessionResponse>>;
