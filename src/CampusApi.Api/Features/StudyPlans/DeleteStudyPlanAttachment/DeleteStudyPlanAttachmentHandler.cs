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

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanAttachment;

public class DeleteStudyPlanAttachmentHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks,
    IFileService fileService
) : ICommandHandler<DeleteStudyPlanAttachmentCommand, Unit>
{
    public async Task<Unit> Handle(DeleteStudyPlanAttachmentCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var attachment = await dbContext.StudyPlanTopicAttachments
            .Include(x => x.StudyPlanTopic!.StudyPlan)
            .SingleOrDefaultAsync(x => x.Id == command.AttachmentId
                && x.StudyPlanTopicId == command.TopicId
                && x.StudyPlanTopic!.StudyPlanId == command.PlanId
                && x.StudyPlanTopic.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(attachment, nameof(StudyPlanTopicAttachment), command.AttachmentId);

        var topic = attachment.StudyPlanTopic!;

        await studyPlanLocks.EnsureEditableAsync(topic.StudyPlan!, cancellationToken);

        var files = await fileService.MarkDeletedAsync([attachment.FileId], cancellationToken);

        dbContext.StudyPlanTopicAttachments.Remove(attachment);
        topic.UpdatedAt = now;
        topic.StudyPlan!.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(files, cancellationToken);

        return Unit.Value;
    }
}
