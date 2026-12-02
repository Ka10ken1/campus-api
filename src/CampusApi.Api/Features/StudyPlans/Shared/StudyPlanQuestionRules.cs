using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Validation;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Data.Enums.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans.Shared;

public static class StudyPlanQuestionRules
{
    public record ValidatedAnswer(Guid? Id, string? Text, Guid? FileId, string? Url, bool IsCorrect, int OrderIndex);

    public static bool IsChoice(StudyPlanQuestionTypeEnum type) =>
        type is StudyPlanQuestionTypeEnum.SingleChoice or StudyPlanQuestionTypeEnum.MultipleChoice;

    public static List<ValidatedAnswer> ValidateAnswers(StudyPlanQuestionTypeEnum type, IReadOnlyList<SaveStudyPlanQuestionAnswerRequest>? answers)
    {
        if (!Enum.IsDefined(type))
        {
            throw new BadRequestException("Unknown question type.");
        }

        answers ??= [];

        var (min, max) = type switch
        {
            StudyPlanQuestionTypeEnum.SingleChoice or StudyPlanQuestionTypeEnum.MultipleChoice => (StudyPlanLimits.MinChoiceAnswers, StudyPlanLimits.MaxAnswersPerQuestion),
            StudyPlanQuestionTypeEnum.Text => (0, StudyPlanLimits.MaxAnswersPerQuestion),
            _ => (0, 1)
        };

        if (answers.Count < min || answers.Count > max)
        {
            throw new BadRequestException(min == max
                ? $"This question needs exactly {min} answer."
                : $"This question needs between {min} and {max} answers.");
        }

        var ids = answers.Where(x => x.Id is not null).Select(x => x.Id!.Value).ToList();

        if (ids.Distinct().Count() != ids.Count)
        {
            throw new BadRequestException("An answer is listed more than once.");
        }

        var validated = new List<ValidatedAnswer>();

        for (var index = 0; index < answers.Count; index++)
        {
            var answer = answers[index];

            validated.Add(type switch
            {
                StudyPlanQuestionTypeEnum.File => new ValidatedAnswer(
                    answer.Id,
                    NoText(answer.Text),
                    answer.FileId ?? throw new BadRequestException("The model answer needs a file."),
                    NoUrl(answer.Url),
                    true,
                    index),
                StudyPlanQuestionTypeEnum.Link => new ValidatedAnswer(
                    answer.Id,
                    NoText(answer.Text),
                    NoFile(answer.FileId),
                    TextRules.OptionalUrl(answer.Url, "The model answer", StudyPlanLimits.UrlMaxLength) ?? throw new BadRequestException("The model answer needs a link."),
                    true,
                    index),
                _ => new ValidatedAnswer(
                    answer.Id,
                    TextRules.Required(answer.Text, "Answer", StudyPlanLimits.AnswerTextMaxLength),
                    NoFile(answer.FileId),
                    NoUrl(answer.Url),
                    !IsChoice(type) || answer.IsCorrect,
                    index)
            });
        }

        if (validated.Where(x => x.Text is not null).Select(x => x.Text!.ToUpperInvariant()).Distinct().Count() != validated.Count(x => x.Text is not null))
        {
            throw new BadRequestException("Two answers have the same text.");
        }

        var correctCount = validated.Count(x => x.IsCorrect);

        if (type == StudyPlanQuestionTypeEnum.SingleChoice && correctCount != 1)
        {
            throw new BadRequestException("A single choice question needs exactly one correct answer.");
        }

        if (type == StudyPlanQuestionTypeEnum.MultipleChoice && correctCount < 1)
        {
            throw new BadRequestException("A multiple choice question needs at least one correct answer.");
        }

        return validated;
    }

    private static string? NoText(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : throw new BadRequestException("This kind of answer can't have text.");

    private static Guid? NoFile(Guid? fileId) =>
        fileId is null ? null : throw new BadRequestException("This kind of answer can't have a file.");

    private static string? NoUrl(string? url) =>
        string.IsNullOrWhiteSpace(url) ? null : throw new BadRequestException("This kind of answer can't have a link.");
}
