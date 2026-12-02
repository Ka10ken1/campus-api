using CampusApi.Data.Domain.StudyPlans;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanEntry;

public class CreateStudyPlanEntryHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks
) : ICommandHandler<CreateStudyPlanEntryCommand, StudyPlanEntryResponse>
{
    public async Task<StudyPlanEntryResponse> Handle(CreateStudyPlanEntryCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        if (command.Minutes < 1 || command.Minutes > StudyPlanLimits.MaxEntryMinutes)
        {
            throw new BadRequestException($"Minutes must be between 1 and {StudyPlanLimits.MaxEntryMinutes}.");
        }

        var topicIds = command.TopicIds ?? [];

        if (topicIds.Distinct().Count() != topicIds.Count)
        {
            throw new BadRequestException("A topic is listed more than once.");
        }

        var plan = await dbContext.StudyPlans
            .SingleOrDefaultAsync(x => x.Id == command.PlanId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(plan, nameof(StudyPlan), command.PlanId);

        await studyPlanLocks.EnsureEditableAsync(plan, cancellationToken);

        var today = StudyPlanSchedule.Today(TimeZoneInfo.FindSystemTimeZoneById(plan.TimeZoneId), now);

        if (command.StudiedOn > today)
        {
            throw new BadRequestException("You can't log study time in the future.");
        }

        if (command.StudiedOn < today.AddDays(-StudyPlanLimits.MaxEntryDaysBack))
        {
            throw new BadRequestException($"You can only log study time from the last {StudyPlanLimits.MaxEntryDaysBack} days.");
        }

        var minutesThatDay = await dbContext.StudyPlanEntries
            .Where(x => x.StudyPlanId == plan.Id && x.StudiedOn == command.StudiedOn)
            .SumAsync(x => x.Minutes, cancellationToken);

        if (minutesThatDay + command.Minutes > StudyPlanLimits.MaxEntryMinutes)
        {
            throw new BadRequestException("That's more study time than there is in a day.");
        }

        var topics = await dbContext.StudyPlanTopics
            .Where(x => x.StudyPlanId == plan.Id && topicIds.Contains(x.Id))
            .ToListAsync(cancellationToken);

        if (topics.Count != topicIds.Count)
        {
            throw new BadRequestException("A topic doesn't belong to this plan.");
        }

        var entry = new StudyPlanEntry
        {
            Id = Guid.CreateVersion7(now),
            StudyPlanId = plan.Id,
            StudiedOn = command.StudiedOn,
            Minutes = command.Minutes,
            CreatedAt = now
        };

        foreach (var topic in topics)
        {
            entry.Topics.Add(new StudyPlanEntryTopic { StudyPlanEntryId = entry.Id, StudyPlanTopicId = topic.Id });

            if (topic.LastStudiedOn is null || topic.LastStudiedOn < command.StudiedOn)
            {
                topic.LastStudiedOn = command.StudiedOn;
            }
        }

        dbContext.StudyPlanEntries.Add(entry);
        plan.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudyPlanEntryResponse
        {
            Id = entry.Id,
            StudiedOn = entry.StudiedOn,
            Minutes = entry.Minutes,
            TopicIds = topicIds,
            CreatedAt = entry.CreatedAt
        };
    }
}
