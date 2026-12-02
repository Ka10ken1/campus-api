using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.ReorderStudyPlanTopics;

public class ReorderStudyPlanTopicsHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks
) : ICommandHandler<ReorderStudyPlanTopicsCommand, Unit>
{
    public async Task<Unit> Handle(ReorderStudyPlanTopicsCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var plan = await dbContext.StudyPlans
            .Include(x => x.Topics)
            .SingleOrDefaultAsync(x => x.Id == command.PlanId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(plan, nameof(StudyPlan), command.PlanId);

        await studyPlanLocks.EnsureEditableAsync(plan, cancellationToken);
        StudyPlanRules.EnsureSameItems(command.TopicIds, plan.Topics.Select(x => x.Id).ToList());

        var topics = plan.Topics.ToDictionary(x => x.Id);

        for (var index = 0; index < command.TopicIds!.Count; index++)
        {
            topics[command.TopicIds[index]].OrderIndex = index;
        }

        plan.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
