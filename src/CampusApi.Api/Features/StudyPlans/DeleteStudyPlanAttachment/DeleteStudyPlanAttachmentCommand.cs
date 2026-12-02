using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanAttachment;

public record DeleteStudyPlanAttachmentCommand(Guid PlanId, Guid TopicId, Guid AttachmentId) : ICommand<Unit>;
