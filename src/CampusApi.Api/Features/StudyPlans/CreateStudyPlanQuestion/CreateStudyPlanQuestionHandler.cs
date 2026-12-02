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

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanQuestion;

public class CreateStudyPlanQuestionHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks,
    IFileService fileService
) : ICommandHandler<CreateStudyPlanQuestionCommand, StudyPlanQuestionResponse>
{
    public async Task<StudyPlanQuestionResponse> Handle(CreateStudyPlanQuestionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var title = TextRules.Required(command.Title, "Question", StudyPlanLimits.QuestionTitleMaxLength);
        var explanation = TextRules.Optional(command.Explanation, "Explanation", StudyPlanLimits.ExplanationMaxLength);
        var answers = StudyPlanQuestionRules.ValidateAnswers(command.Type, command.Answers);

        if (answers.Any(x => x.Id is not null))
        {
            throw new BadRequestException("A new question can't reuse existing answers.");
        }

        var topic = await dbContext.StudyPlanTopics
            .Include(x => x.StudyPlan)
            .SingleOrDefaultAsync(x => x.Id == command.TopicId
                && x.StudyPlanId == command.PlanId
                && x.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(topic, nameof(StudyPlanTopic), command.TopicId);

        await studyPlanLocks.EnsureEditableAsync(topic.StudyPlan!, cancellationToken);

        var questionCount = await dbContext.StudyPlanQuestions.CountAsync(x => x.StudyPlanTopicId == topic.Id, cancellationToken);

        if (questionCount >= StudyPlanLimits.MaxQuestionsPerTopic)
        {
            throw new BadRequestException($"A topic can have at most {StudyPlanLimits.MaxQuestionsPerTopic} questions.");
        }

        var lastOrderIndex = await dbContext.StudyPlanQuestions
            .Where(x => x.StudyPlanTopicId == topic.Id)
            .MaxAsync(x => (int?)x.OrderIndex, cancellationToken);

        var now = timeProvider.GetUtcNow();

        var question = new StudyPlanQuestion
        {
            Id = Guid.CreateVersion7(now),
            StudyPlanTopicId = topic.Id,
            Type = command.Type,
            Title = title,
            Explanation = explanation,
            OrderIndex = (lastOrderIndex ?? -1) + 1,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var answer in answers)
        {
            if (answer.FileId is { } fileId)
            {
                await fileService.PlaceAsync(fileId, userId, FileBucketKeys.StudyPlanFiles, topic.StudyPlan!.MediaStoreId, cancellationToken);
            }

            question.Answers.Add(new StudyPlanQuestionAnswer
            {
                Id = Guid.CreateVersion7(now),
                Text = answer.Text,
                FileId = answer.FileId,
                Url = answer.Url,
                IsCorrect = answer.IsCorrect,
                OrderIndex = answer.OrderIndex
            });
        }

        dbContext.StudyPlanQuestions.Add(question);
        topic.UpdatedAt = now;
        topic.StudyPlan!.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = await dbContext.StudyPlanQuestions
            .Where(x => x.Id == question.Id)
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
            .SingleAsync(cancellationToken);

        return WithSignedFiles(response);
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
