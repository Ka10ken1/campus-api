using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.ReorderStudyPlanQuestions;

public class ReorderStudyPlanQuestionsHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks
) : ICommandHandler<ReorderStudyPlanQuestionsCommand, Unit>
{
    public async Task<Unit> Handle(ReorderStudyPlanQuestionsCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var topic = await dbContext.StudyPlanTopics
            .Include(x => x.StudyPlan)
            .Include(x => x.Questions)
            .SingleOrDefaultAsync(x => x.Id == command.TopicId
                && x.StudyPlanId == command.PlanId
                && x.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(topic, nameof(StudyPlanTopic), command.TopicId);

        await studyPlanLocks.EnsureEditableAsync(topic.StudyPlan!, cancellationToken);
        StudyPlanRules.EnsureSameItems(command.QuestionIds, topic.Questions.Select(x => x.Id).ToList());

        var questions = topic.Questions.ToDictionary(x => x.Id);

        for (var index = 0; index < command.QuestionIds!.Count; index++)
        {
            questions[command.QuestionIds[index]].OrderIndex = index;
        }

        topic.UpdatedAt = now;
        topic.StudyPlan!.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
