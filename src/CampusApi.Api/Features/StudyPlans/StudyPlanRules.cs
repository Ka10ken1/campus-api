using CampusApi.Api.Common.Exceptions;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Enums;
using CampusApi.Data.StudyPlans;

namespace CampusApi.Api.Features.StudyPlans;

public static class StudyPlanRules
{
    public record ValidatedPlan(
        StudyPlanKind Kind,
        string Title,
        string? Notes,
        DateOnly? ExamDate,
        StudyWeekdays StudyWeekdays,
        int MinutesPerDay,
        string TimeZoneId,
        TimeOnly? ReminderTime);

    public static ValidatedPlan Validate(
        StudyPlanKind kind,
        string? title,
        string? notes,
        DateOnly? examDate,
        IReadOnlyCollection<DayOfWeek>? studyWeekdays,
        int minutesPerDay,
        string? timeZoneId,
        TimeOnly? reminderTime,
        DateOnly? currentExamDate,
        DateTimeOffset now)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new BadRequestException("Choose what kind of plan this is.");
        }

        var normalizedTitle = RequiredText(title, "Title", StudyPlanLimits.TitleMaxLength);
        var normalizedNotes = OptionalText(notes, "Notes", StudyPlanLimits.NotesMaxLength);

        var timeZone = FindTimeZone(timeZoneId);
        var today = StudyPlanSchedule.Today(timeZone, now);

        if (kind == StudyPlanKind.Exam)
        {
            if (examDate is not { } date)
            {
                throw new BadRequestException("An exam plan needs the exam date.");
            }

            if (date != currentExamDate && date < today)
            {
                throw new BadRequestException("The exam date can't be in the past.");
            }

            if (date > today.AddDays(StudyPlanLimits.MaxExamDaysAhead))
            {
                throw new BadRequestException($"The exam date must be within {StudyPlanLimits.MaxExamDaysAhead} days.");
            }
        }
        else if (examDate is not null)
        {
            throw new BadRequestException("Only exam plans have an exam date.");
        }

        var weekdays = ToWeekdays(studyWeekdays);

        if (weekdays == 0)
        {
            throw new BadRequestException("Choose at least one study day.");
        }

        if (minutesPerDay < StudyPlanLimits.MinMinutesPerDay || minutesPerDay > StudyPlanLimits.MaxMinutesPerDay)
        {
            throw new BadRequestException($"Minutes per day must be between {StudyPlanLimits.MinMinutesPerDay} and {StudyPlanLimits.MaxMinutesPerDay}.");
        }

        return new ValidatedPlan(
            kind,
            normalizedTitle,
            normalizedNotes,
            examDate,
            weekdays,
            minutesPerDay,
            timeZone.Id,
            reminderTime is { } time ? new TimeOnly(time.Hour, time.Minute) : null);
    }

    public static string RequiredText(string? value, string name, int maxLength)
    {
        var normalized = value?.Trim();

        if (string.IsNullOrEmpty(normalized))
        {
            throw new BadRequestException($"{name} can't be empty.");
        }

        if (normalized.Length > maxLength)
        {
            throw new BadRequestException($"{name} must be at most {maxLength} characters.");
        }

        return normalized;
    }

    public static string? OptionalText(string? value, string name, int maxLength)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        if (normalized?.Length > maxLength)
        {
            throw new BadRequestException($"{name} must be at most {maxLength} characters.");
        }

        return normalized;
    }

    public static string? OptionalUrl(string? value, string name)
    {
        var normalized = OptionalText(value, name, StudyPlanLimits.UrlMaxLength);

        if (normalized is not null
            && (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)))
        {
            throw new BadRequestException($"{name} must be a web link starting with http:// or https://.");
        }

        return normalized;
    }

    public static (StudyPlanTopicConfidence? Confidence, int? EstimatedMinutes) ValidateTopic(StudyPlanTopicConfidence? confidence, int? estimatedMinutes)
    {
        if (confidence is { } value && !Enum.IsDefined(value))
        {
            throw new BadRequestException("Unknown confidence level.");
        }

        if (estimatedMinutes is < 1 or > StudyPlanLimits.MaxEstimatedMinutes)
        {
            throw new BadRequestException($"Estimated minutes must be between 1 and {StudyPlanLimits.MaxEstimatedMinutes}.");
        }

        return (confidence, estimatedMinutes);
    }

    public static void EnsureSameItems(IReadOnlyCollection<Guid>? ids, IReadOnlyCollection<Guid> existing)
    {
        if (ids is null || ids.Count != existing.Count || ids.Distinct().Count() != ids.Count || !ids.All(existing.Contains))
        {
            throw new BadRequestException("The new order must list every item exactly once.");
        }
    }

    public static void EnsureEditable(StudyPlan plan)
    {
        if (plan.CompletedAt is not null || plan.ArchivedAt is not null)
        {
            throw new ConflictException("This plan is finished or archived. Restore it to make changes.");
        }
    }

    public static TimeZoneInfo FindTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || timeZoneId.Length > StudyPlanLimits.TimeZoneIdMaxLength)
        {
            throw new BadRequestException("A valid time zone is required.");
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim());
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new BadRequestException("A valid time zone is required.");
        }
    }

    public static StudyWeekdays ToWeekdays(IEnumerable<DayOfWeek>? days)
    {
        var weekdays = (StudyWeekdays)0;

        foreach (var day in days ?? [])
        {
            if (!Enum.IsDefined(day))
            {
                throw new BadRequestException("Study days contain an unknown day.");
            }

            weekdays |= StudyPlanSchedule.ToWeekday(day);
        }

        return weekdays;
    }

    public static List<DayOfWeek> FromWeekdays(StudyWeekdays weekdays) =>
        Enum.GetValues<DayOfWeek>()
            .Where(x => weekdays.HasFlag(StudyPlanSchedule.ToWeekday(x)))
            .OrderBy(x => ((int)x + 6) % 7)
            .ToList();
}
