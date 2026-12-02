using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Common.Validation;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums.StudyPlans;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanTopic;

public class CreateStudyPlanTopicHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks
) : ICommandHandler<CreateStudyPlanTopicCommand, StudyPlanTopicResponse>
{
    public async Task<StudyPlanTopicResponse> Handle(CreateStudyPlanTopicCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var title = TextRules.Required(command.Title, "Title", StudyPlanLimits.TitleMaxLength);
        var notes = TextRules.Optional(command.Notes, "Notes", StudyPlanLimits.NotesMaxLength);
        var (confidence, estimatedMinutes) = StudyPlanRules.ValidateTopic(command.Confidence, command.EstimatedMinutes);

        var plan = await dbContext.StudyPlans
            .SingleOrDefaultAsync(x => x.Id == command.PlanId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(plan, nameof(StudyPlan), command.PlanId);

        await studyPlanLocks.EnsureEditableAsync(plan, cancellationToken);

        var topicCount = await dbContext.StudyPlanTopics.CountAsync(x => x.StudyPlanId == plan.Id, cancellationToken);

        if (topicCount >= StudyPlanLimits.MaxTopicsPerPlan)
        {
            throw new BadRequestException($"A plan can have at most {StudyPlanLimits.MaxTopicsPerPlan} topics.");
        }

        var lastOrderIndex = await dbContext.StudyPlanTopics
            .Where(x => x.StudyPlanId == plan.Id)
            .MaxAsync(x => (int?)x.OrderIndex, cancellationToken);

        var topic = new StudyPlanTopic
        {
            Id = Guid.CreateVersion7(now),
            StudyPlanId = plan.Id,
            Title = title,
            Notes = notes,
            OrderIndex = (lastOrderIndex ?? -1) + 1,
            Confidence = confidence ?? StudyPlanTopicConfidenceEnum.NotStarted,
            EstimatedMinutes = estimatedMinutes,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.StudyPlanTopics.Add(topic);
        plan.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudyPlanTopicResponse
        {
            Id = topic.Id,
            Title = topic.Title,
            Notes = topic.Notes,
            OrderIndex = topic.OrderIndex,
            Confidence = topic.Confidence,
            EstimatedMinutes = topic.EstimatedMinutes,
            LastStudiedOn = topic.LastStudiedOn,
            QuestionCount = 0,
            Attachments = []
        };
    }
}
