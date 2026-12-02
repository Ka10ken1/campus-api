using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.StudySessions.Dtos;

namespace CampusApi.Api.Features.StudySessions.GetConversationStudySessions;

public record GetConversationStudySessionsQuery(Guid ConversationId) : IQuery<List<StudySessionResponse>>;
