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

namespace CampusApi.Api.Features.StudyPlans.UpdateStudyPlanQuestion;

public class UpdateStudyPlanQuestionHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks,
    IFileService fileService
) : ICommandHandler<UpdateStudyPlanQuestionCommand, StudyPlanQuestionResponse>
{
    public async Task<StudyPlanQuestionResponse> Handle(UpdateStudyPlanQuestionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var title = TextRules.Required(command.Title, "Question", StudyPlanLimits.QuestionTitleMaxLength);
        var explanation = TextRules.Optional(command.Explanation, "Explanation", StudyPlanLimits.ExplanationMaxLength);
        var answers = StudyPlanQuestionRules.ValidateAnswers(command.Type, command.Answers);

        var question = await dbContext.StudyPlanQuestions
            .Include(x => x.Answers)
            .Include(x => x.StudyPlanTopic!.StudyPlan)
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == command.QuestionId
                && x.StudyPlanTopicId == command.TopicId
                && x.StudyPlanTopic!.StudyPlanId == command.PlanId
                && x.StudyPlanTopic.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(question, nameof(StudyPlanQuestion), command.QuestionId);

        var topic = question.StudyPlanTopic!;
        var plan = topic.StudyPlan!;

        await studyPlanLocks.EnsureEditableAsync(plan, cancellationToken);

        if (command.Type != question.Type)
        {
            throw new BadRequestException("A question's type can't be changed. Create a new question instead.");
        }

        var existing = question.Answers.ToDictionary(x => x.Id);

        if (answers.Any(x => x.Id is { } id && !existing.ContainsKey(id)))
        {
            throw new BadRequestException("An answer doesn't belong to this question.");
        }

        var now = timeProvider.GetUtcNow();
        var replacedFileIds = new List<Guid>();
        var keptIds = answers.Where(x => x.Id is not null).Select(x => x.Id!.Value).ToHashSet();

        foreach (var removed in question.Answers.Where(x => !keptIds.Contains(x.Id)).ToList())
        {
            if (removed.FileId is { } fileId)
            {
                replacedFileIds.Add(fileId);
            }

            dbContext.StudyPlanQuestionAnswers.Remove(removed);
        }

        foreach (var answer in answers)
        {
            var current = answer.Id is { } id ? existing[id] : null;

            if (answer.FileId is { } fileId && fileId != current?.FileId)
            {
                await fileService.PlaceAsync(fileId, userId, FileBucketKeys.StudyPlanFiles, plan.MediaStoreId, cancellationToken);

                if (current?.FileId is { } previousFileId)
                {
                    replacedFileIds.Add(previousFileId);
                }
            }

            if (current is null)
            {
                dbContext.StudyPlanQuestionAnswers.Add(new StudyPlanQuestionAnswer
                {
                    Id = Guid.CreateVersion7(now),
                    StudyPlanQuestionId = question.Id,
                    Text = answer.Text,
                    FileId = answer.FileId,
                    Url = answer.Url,
                    IsCorrect = answer.IsCorrect,
                    OrderIndex = answer.OrderIndex
                });

                continue;
            }

            current.Text = answer.Text;
            current.FileId = answer.FileId;
            current.Url = answer.Url;
            current.IsCorrect = answer.IsCorrect;
            current.OrderIndex = answer.OrderIndex;
        }

        var files = await fileService.MarkDeletedAsync(replacedFileIds, cancellationToken);

        question.Title = title;
        question.Explanation = explanation;
        question.UpdatedAt = now;
        topic.UpdatedAt = now;
        plan.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(files, cancellationToken);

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
