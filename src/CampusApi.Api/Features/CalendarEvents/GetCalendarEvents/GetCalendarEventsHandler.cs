using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.CalendarEvents.Dtos;
using CampusApi.Data;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.CalendarEvents.Shared;

namespace CampusApi.Api.Features.CalendarEvents.GetCalendarEvents;

public class GetCalendarEventsHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetCalendarEventsQuery, List<CalendarEventResponse>>
{
    public async Task<List<CalendarEventResponse>> Handle(GetCalendarEventsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (query.From is null || query.To is null)
        {
            throw new BadRequestException("Both 'from' and 'to' are required.");
        }

        var from = query.From.Value.ToUniversalTime();
        var to = query.To.Value.ToUniversalTime();

        if (to <= from)
        {
            throw new BadRequestException("'to' must be after 'from'.");
        }

        if (to - from > TimeSpan.FromDays(CalendarLimits.MaxRangeDays))
        {
            throw new BadRequestException($"The range can be at most {CalendarLimits.MaxRangeDays} days.");
        }

        return await dbContext.CalendarEvents
            .Where(x => x.OwnerUserId == userId && x.StartsAt < to && x.EndsAt > from)
            .OrderBy(x => x.StartsAt)
            .ThenBy(x => x.Id)
            .Take(CalendarLimits.MaxRangeResults)
            .Select(x => new CalendarEventResponse
            {
                Id = x.Id,
                Title = x.Title,
                Notes = x.Notes,
                Location = x.Location,
                StartsAt = x.StartsAt,
                EndsAt = x.EndsAt,
                IsAllDay = x.IsAllDay,
                ReminderMinutesBefore = x.ReminderMinutesBefore,
                StudySessionId = x.StudySessionId
            })
            .ToListAsync(cancellationToken);
    }
}
