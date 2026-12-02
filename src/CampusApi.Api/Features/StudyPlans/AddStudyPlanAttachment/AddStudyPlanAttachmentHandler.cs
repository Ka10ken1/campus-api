using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.StudyPlans.AddStudyPlanAttachment;

public class AddStudyPlanAttachmentHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks,
    IFileService fileService
) : ICommandHandler<AddStudyPlanAttachmentCommand, StudyPlanAttachmentResponse>
{
    public async Task<StudyPlanAttachmentResponse> Handle(AddStudyPlanAttachmentCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var topic = await dbContext.StudyPlanTopics
            .Include(x => x.StudyPlan)
            .SingleOrDefaultAsync(x => x.Id == command.TopicId
                && x.StudyPlanId == command.PlanId
                && x.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(topic, nameof(StudyPlanTopic), command.TopicId);

        await studyPlanLocks.EnsureEditableAsync(topic.StudyPlan!, cancellationToken);

        var attachmentCount = await dbContext.StudyPlanTopicAttachments.CountAsync(x => x.StudyPlanTopicId == topic.Id, cancellationToken);

        if (attachmentCount >= StudyPlanLimits.MaxAttachmentsPerTopic)
        {
            throw new BadRequestException($"A topic can have at most {StudyPlanLimits.MaxAttachmentsPerTopic} files.");
        }

        var file = await fileService.PlaceAsync(command.FileId, userId, FileBucketKeys.StudyPlanFiles, topic.StudyPlan!.MediaStoreId, cancellationToken);

        var now = timeProvider.GetUtcNow();

        var attachment = new StudyPlanTopicAttachment
        {
            Id = Guid.CreateVersion7(now),
            StudyPlanTopicId = topic.Id,
            FileId = file.Id,
            CreatedAt = now
        };

        dbContext.StudyPlanTopicAttachments.Add(attachment);
        topic.UpdatedAt = now;
        topic.StudyPlan.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudyPlanAttachmentResponse
        {
            Id = attachment.Id,
            File = new StudyPlanFileResponse
            {
                Id = file.Id,
                ContentType = file.ContentType,
                FileName = file.OriginalFileName,
                SizeBytes = file.SizeBytes,
                StorageKey = file.StorageKey,
                Url = fileService.CreateDownloadUrl(FileBucketKeys.StudyPlanFiles, file.StorageKey, file.OriginalFileName)
            },
            CreatedAt = attachment.CreatedAt
        };
    }
}
