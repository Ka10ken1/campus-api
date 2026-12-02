using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudySessions.Dtos;

namespace CampusApi.Api.Features.StudySessions.GetStudySession;

public record GetStudySessionQuery(Guid SessionId) : IQuery<StudySessionResponse>;
