using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanEntry;

public class DeleteStudyPlanEntryHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks
) : ICommandHandler<DeleteStudyPlanEntryCommand, Unit>
{
    public async Task<Unit> Handle(DeleteStudyPlanEntryCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var entry = await dbContext.StudyPlanEntries
            .Include(x => x.StudyPlan)
            .Include(x => x.Topics)
            .SingleOrDefaultAsync(x => x.Id == command.EntryId
                && x.StudyPlanId == command.PlanId
                && x.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(entry, nameof(StudyPlanEntry), command.EntryId);

        await studyPlanLocks.EnsureEditableAsync(entry.StudyPlan!, cancellationToken);

        var topicIds = entry.Topics.Select(x => x.StudyPlanTopicId).ToList();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        dbContext.StudyPlanEntries.Remove(entry);
        entry.StudyPlan!.UpdatedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);

        var topics = await dbContext.StudyPlanTopics
            .Where(x => topicIds.Contains(x.Id))
            .Select(x => new
            {
                Topic = x,
                LastStudiedOn = x.EntryTopics.Max(e => (DateOnly?)e.StudyPlanEntry!.StudiedOn)
            })
            .ToListAsync(cancellationToken);

        foreach (var item in topics)
        {
            item.Topic.LastStudiedOn = item.LastStudiedOn;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
