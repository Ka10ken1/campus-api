using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.StudyPlans.GetStudyPlanQuestions;

public class GetStudyPlanQuestionsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IFileService fileService
) : IQueryHandler<GetStudyPlanQuestionsQuery, List<StudyPlanQuestionResponse>>
{
    public async Task<List<StudyPlanQuestionResponse>> Handle(GetStudyPlanQuestionsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var topicExists = await dbContext.StudyPlanTopics
            .AnyAsync(x => x.Id == query.TopicId
                && x.StudyPlanId == query.PlanId
                && x.StudyPlan!.OwnerUserId == userId, cancellationToken);

        if (!topicExists)
        {
            EntityNotFoundException.Throw(nameof(StudyPlanTopic), query.TopicId);
        }

        var questions = await dbContext.StudyPlanQuestions
            .Where(x => x.StudyPlanTopicId == query.TopicId)
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.CreatedAt)
            .Select(x => new StudyPlanQuestionResponse
            {
                Id = x.Id,
                TopicId = x.StudyPlanTopicId,
                Type = x.Type,
                Title = x.Title,
                Explanation = x.Explanation,
                OrderIndex = x.OrderIndex,
                Answers = x.Answers
                    .OrderBy(a => a.OrderIndex)
                    .Select(a => new StudyPlanQuestionAnswerResponse
                    {
                        Id = a.Id,
                        Text = a.Text,
                        File = a.FileId == null
                            ? null
                            : new StudyPlanFileResponse
                            {
                                Id = a.File!.Id,
                                ContentType = a.File.ContentType,
                                FileName = a.File.OriginalFileName,
                                SizeBytes = a.File.SizeBytes,
                                StorageKey = a.File.StorageKey
                            },
                        Url = a.Url,
                        IsCorrect = a.IsCorrect,
                        OrderIndex = a.OrderIndex
                    })
                    .ToList(),
                AttemptCount = x.Attempts.Count,
                CorrectAttemptCount = x.Attempts.Count(a => a.IsCorrect),
                LastAttemptedAt = x.Attempts.Max(a => (DateTimeOffset?)a.AttemptedAt),
                LastAttemptCorrect = x.Attempts.OrderByDescending(a => a.AttemptedAt).Select(a => (bool?)a.IsCorrect).FirstOrDefault()
            })
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return questions.Select(WithSignedFiles).ToList();
    }

    private StudyPlanQuestionResponse WithSignedFiles(StudyPlanQuestionResponse question) => question with
    {
        Answers = question.Answers
            .Select(a => a.File is null
                ? a
                : a with { File = a.File with { Url = fileService.CreateDownloadUrl(FileBucketKeys.StudyPlanFiles, a.File.StorageKey, a.File.FileName) } })
            .ToList()
    };
}
