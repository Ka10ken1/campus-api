using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Common.Validation;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.StudyPlans.UpdateStudyPlanTopic;

public class UpdateStudyPlanTopicHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks,
    IFileService fileService
) : ICommandHandler<UpdateStudyPlanTopicCommand, StudyPlanTopicResponse>
{
    public async Task<StudyPlanTopicResponse> Handle(UpdateStudyPlanTopicCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var title = TextRules.Required(command.Title, "Title", StudyPlanLimits.TitleMaxLength);
        var notes = TextRules.Optional(command.Notes, "Notes", StudyPlanLimits.NotesMaxLength);
        var (confidence, estimatedMinutes) = StudyPlanRules.ValidateTopic(command.Confidence, command.EstimatedMinutes);

        var topic = await dbContext.StudyPlanTopics
            .Include(x => x.StudyPlan)
            .SingleOrDefaultAsync(x => x.Id == command.TopicId
                && x.StudyPlanId == command.PlanId
                && x.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(topic, nameof(StudyPlanTopic), command.TopicId);

        await studyPlanLocks.EnsureEditableAsync(topic.StudyPlan!, cancellationToken);

        topic.Title = title;
        topic.Notes = notes;
        topic.Confidence = confidence ?? topic.Confidence;
        topic.EstimatedMinutes = estimatedMinutes;
        topic.UpdatedAt = now;
        topic.StudyPlan!.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = await dbContext.StudyPlanTopics
            .Where(x => x.Id == topic.Id)
            .Select(x => new StudyPlanTopicResponse
            {
                Id = x.Id,
                Title = x.Title,
                Notes = x.Notes,
                OrderIndex = x.OrderIndex,
                Confidence = x.Confidence,
                EstimatedMinutes = x.EstimatedMinutes,
                LastStudiedOn = x.LastStudiedOn,
                QuestionCount = x.Questions.Count,
                Attachments = x.Attachments
                    .OrderBy(a => a.CreatedAt)
                    .Select(a => new StudyPlanAttachmentResponse
                    {
                        Id = a.Id,
                        File = new StudyPlanFileResponse
                        {
                            Id = a.FileId,
                            ContentType = a.File!.ContentType,
                            FileName = a.File.OriginalFileName,
                            SizeBytes = a.File.SizeBytes,
                            StorageKey = a.File.StorageKey
                        },
                        CreatedAt = a.CreatedAt
                    })
                    .ToList()
            })
            .SingleAsync(cancellationToken);

        return response with
        {
            Attachments = response.Attachments
                .Select(a => a with { File = a.File with { Url = fileService.CreateDownloadUrl(FileBucketKeys.StudyPlanFiles, a.File.StorageKey, a.File.FileName) } })
                .ToList()
        };
    }
}
