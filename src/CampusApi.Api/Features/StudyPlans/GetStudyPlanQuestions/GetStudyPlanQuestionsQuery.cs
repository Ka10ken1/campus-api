using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlanQuestions;

public record GetStudyPlanQuestionsQuery(Guid PlanId, Guid TopicId) : IQuery<List<StudyPlanQuestionResponse>>;
