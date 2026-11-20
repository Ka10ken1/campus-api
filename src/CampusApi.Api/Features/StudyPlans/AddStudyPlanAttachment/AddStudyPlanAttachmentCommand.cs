using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.StudyPlans.Dtos;

namespace CampusApi.Api.Features.StudyPlans.AddStudyPlanAttachment;

public record AddStudyPlanAttachmentCommand(Guid PlanId, Guid TopicId, Guid FileId) : ICommand<StudyPlanAttachmentResponse>;
