using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Common.Validation;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums.StudyPlans;
using CampusApi.Storage;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.StudyPlans.CreateStudyPlanQuestionAttempt;

public class CreateStudyPlanQuestionAttemptHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IFileService fileService
) : ICommandHandler<CreateStudyPlanQuestionAttemptCommand, StudyPlanQuestionAttemptResponse>
{
    public async Task<StudyPlanQuestionAttemptResponse> Handle(CreateStudyPlanQuestionAttemptCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var question = await dbContext.StudyPlanQuestions
            .Include(x => x.Answers)
            .Include(x => x.StudyPlanTopic!.StudyPlan)
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.Id == command.QuestionId
                && x.StudyPlanTopicId == command.TopicId
                && x.StudyPlanTopic!.StudyPlanId == command.PlanId
                && x.StudyPlanTopic.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(question, nameof(StudyPlanQuestion), command.QuestionId);

        var plan = question.StudyPlanTopic!.StudyPlan!;

        StudyPlanRules.EnsureNotFinished(plan);

        var selectedIds = command.AnswerIds ?? [];
        var choice = StudyPlanQuestionRules.IsChoice(question.Type);

        if (!choice && selectedIds.Count > 0)
        {
            throw new BadRequestException("This question isn't answered by picking answers.");
        }

        if (question.Type != StudyPlanQuestionTypeEnum.Text && !string.IsNullOrWhiteSpace(command.ResponseText))
        {
            throw new BadRequestException("This question isn't answered with text.");
        }

        if (question.Type != StudyPlanQuestionTypeEnum.File && command.ResponseFileId is not null)
        {
            throw new BadRequestException("This question isn't answered with a file.");
        }

        if (question.Type != StudyPlanQuestionTypeEnum.Link && !string.IsNullOrWhiteSpace(command.ResponseUrl))
        {
            throw new BadRequestException("This question isn't answered with a link.");
        }

        string? responseText = null;
        string? responseUrl = null;
        FileObject? responseFile = null;
        bool isCorrect;

        switch (question.Type)
        {
            case StudyPlanQuestionTypeEnum.SingleChoice or StudyPlanQuestionTypeEnum.MultipleChoice:
            {
                var answerIds = question.Answers.Select(x => x.Id).ToHashSet();

                if (selectedIds.Count == 0 || selectedIds.Distinct().Count() != selectedIds.Count || !selectedIds.All(answerIds.Contains))
                {
                    throw new BadRequestException("Pick answers from this question.");
                }

                if (question.Type == StudyPlanQuestionTypeEnum.SingleChoice && selectedIds.Count != 1)
                {
                    throw new BadRequestException("Pick exactly one answer.");
                }

                var correctIds = question.Answers.Where(x => x.IsCorrect).Select(x => x.Id).ToHashSet();

                isCorrect = correctIds.SetEquals(selectedIds);

                break;
            }

            case StudyPlanQuestionTypeEnum.Text:
            {
                responseText = TextRules.Required(command.ResponseText, "Your answer", StudyPlanLimits.AnswerTextMaxLength);

                var text = responseText;
                var matches = question.Answers.Any(x => string.Equals(x.Text, text, StringComparison.OrdinalIgnoreCase));

                isCorrect = matches || (command.IsCorrect ?? throw new BadRequestException("Mark whether you got it right."));

                break;
            }

            case StudyPlanQuestionTypeEnum.File:
            {
                var fileId = command.ResponseFileId ?? throw new BadRequestException("Upload your answer.");

                isCorrect = command.IsCorrect ?? throw new BadRequestException("Mark whether you got it right.");
                responseFile = await fileService.PlaceAsync(fileId, userId, FileBucketKeys.StudyPlanFiles, plan.MediaStoreId, cancellationToken);

                break;
            }

            default:
            {
                responseUrl = TextRules.OptionalUrl(command.ResponseUrl, "Your answer", StudyPlanLimits.UrlMaxLength) ?? throw new BadRequestException("Add a link as your answer.");
                isCorrect = command.IsCorrect ?? throw new BadRequestException("Mark whether you got it right.");

                break;
            }
        }

        var now = timeProvider.GetUtcNow();

        var attempt = new StudyPlanQuestionAttempt
        {
            Id = Guid.CreateVersion7(now),
            StudyPlanQuestionId = question.Id,
            ResponseText = responseText,
            ResponseFileId = responseFile?.Id,
            ResponseUrl = responseUrl,
            IsCorrect = isCorrect,
            AttemptedAt = now
        };

        foreach (var answerId in selectedIds)
        {
            attempt.SelectedAnswers.Add(new StudyPlanQuestionAttemptAnswer
            {
                StudyPlanQuestionAttemptId = attempt.Id,
                StudyPlanQuestionAnswerId = answerId
            });
        }

        dbContext.StudyPlanQuestionAttempts.Add(attempt);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new StudyPlanQuestionAttemptResponse
        {
            Id = attempt.Id,
            QuestionId = question.Id,
            IsCorrect = attempt.IsCorrect,
            ResponseText = attempt.ResponseText,
            ResponseFile = responseFile is null
                ? null
                : new StudyPlanFileResponse
                {
                    Id = responseFile.Id,
                    ContentType = responseFile.ContentType,
                    FileName = responseFile.OriginalFileName,
                    SizeBytes = responseFile.SizeBytes,
                    StorageKey = responseFile.StorageKey,
                    Url = fileService.CreateDownloadUrl(FileBucketKeys.StudyPlanFiles, responseFile.StorageKey, responseFile.OriginalFileName)
                },
            ResponseUrl = attempt.ResponseUrl,
            SelectedAnswerIds = selectedIds,
            AttemptedAt = attempt.AttemptedAt
        };
    }
}
