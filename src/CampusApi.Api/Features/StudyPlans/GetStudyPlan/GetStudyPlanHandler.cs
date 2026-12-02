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

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlan;

public class GetStudyPlanHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IFileService fileService,
    IStudyPlanProgressReader progressReader
) : IQueryHandler<GetStudyPlanQuery, StudyPlanDetailsResponse>
{
    public async Task<StudyPlanDetailsResponse> Handle(GetStudyPlanQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var plan = await dbContext.StudyPlans
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == query.PlanId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(plan, nameof(StudyPlan), query.PlanId);

        var progress = (await progressReader.ReadAsync([plan], cancellationToken))[plan.Id];

        var topics = await dbContext.StudyPlanTopics
            .Where(x => x.StudyPlanId == query.PlanId)
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.CreatedAt)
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
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return new StudyPlanDetailsResponse
        {
            Plan = new StudyPlanResponse
            {
                Id = plan.Id,
                Kind = plan.Kind,
                Title = plan.Title,
                Notes = plan.Notes,
                ExamDate = plan.ExamDate,
                StudyWeekdays = StudyPlanRules.FromWeekdays(plan.StudyWeekdays),
                MinutesPerDay = plan.MinutesPerDay,
                TimeZoneId = plan.TimeZoneId,
                ReminderTime = plan.ReminderTime,
                CompletedAt = plan.CompletedAt,
                ArchivedAt = plan.ArchivedAt,
                IsLocked = progress.IsLocked,
                Progress = progress.Progress,
                CreatedAt = plan.CreatedAt,
                UpdatedAt = plan.UpdatedAt
            },
            Today = progress.Today,
            Topics = topics
                .Select(t => t with
                {
                    Attachments = t.Attachments
                        .Select(a => a with { File = a.File with { Url = fileService.CreateDownloadUrl(FileBucketKeys.StudyPlanFiles, a.File.StorageKey, a.File.FileName) } })
                        .ToList()
                })
                .ToList()
        };
    }
}
