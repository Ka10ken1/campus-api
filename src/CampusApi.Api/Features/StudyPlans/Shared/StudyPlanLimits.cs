namespace CampusApi.Api.Features.StudyPlans.Shared;

public static class StudyPlanLimits
{
    public const int TitleMaxLength = 200;
    public const int NotesMaxLength = 2000;
    public const int TimeZoneIdMaxLength = 100;
    public const int MinMinutesPerDay = 5;
    public const int MaxMinutesPerDay = 1440;
    public const int MaxExamDaysAhead = 730;

    public const int MaxTopicsPerPlan = 200;
    public const int MaxEstimatedMinutes = 100_000;
    public const int MaxAttachmentsPerTopic = 20;

    public const int MaxQuestionsPerTopic = 200;
    public const int QuestionTitleMaxLength = 1000;
    public const int ExplanationMaxLength = 4000;
    public const int MinChoiceAnswers = 2;
    public const int MaxAnswersPerQuestion = 10;
    public const int AnswerTextMaxLength = 4000;
    public const int UrlMaxLength = 2000;

    public const int MaxEntryMinutes = 1440;
    public const int MaxEntryDaysBack = 365;
    public const int MaxEntriesPageSize = 100;
}
