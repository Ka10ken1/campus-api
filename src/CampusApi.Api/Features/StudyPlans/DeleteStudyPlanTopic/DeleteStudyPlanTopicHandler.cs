using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanTopic;

public class DeleteStudyPlanTopicHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks,
    IFileService fileService
) : ICommandHandler<DeleteStudyPlanTopicCommand, Unit>
{
    public async Task<Unit> Handle(DeleteStudyPlanTopicCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var topic = await dbContext.StudyPlanTopics
            .Include(x => x.StudyPlan)
            .SingleOrDefaultAsync(x => x.Id == command.TopicId
                && x.StudyPlanId == command.PlanId
                && x.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(topic, nameof(StudyPlanTopic), command.TopicId);

        await studyPlanLocks.EnsureEditableAsync(topic.StudyPlan!, cancellationToken);

        var attachmentFileIds = await dbContext.StudyPlanTopicAttachments
            .Where(x => x.StudyPlanTopicId == topic.Id)
            .Select(x => x.FileId)
            .ToListAsync(cancellationToken);

        var answerFileIds = await dbContext.StudyPlanQuestionAnswers
            .Where(x => x.StudyPlanQuestion!.StudyPlanTopicId == topic.Id && x.FileId != null)
            .Select(x => x.FileId!.Value)
            .ToListAsync(cancellationToken);

        var responseFileIds = await dbContext.StudyPlanQuestionAttempts
            .Where(x => x.StudyPlanQuestion!.StudyPlanTopicId == topic.Id && x.ResponseFileId != null)
            .Select(x => x.ResponseFileId!.Value)
            .ToListAsync(cancellationToken);

        var files = await fileService.MarkDeletedAsync([.. attachmentFileIds, .. answerFileIds, .. responseFileIds], cancellationToken);

        dbContext.StudyPlanTopics.Remove(topic);
        topic.StudyPlan!.UpdatedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(files, cancellationToken);

        return Unit.Value;
    }
}
