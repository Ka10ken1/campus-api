using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudySessions.Dtos;

namespace CampusApi.Api.Features.StudySessions.GetStudySession;

public record GetStudySessionQuery(Guid SessionId) : IQuery<StudySessionResponse>;
