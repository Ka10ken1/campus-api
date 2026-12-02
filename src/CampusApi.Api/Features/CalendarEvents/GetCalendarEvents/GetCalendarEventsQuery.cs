using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.CalendarEvents.Dtos;

namespace CampusApi.Api.Features.CalendarEvents.GetCalendarEvents;

public record GetCalendarEventsQuery(DateTimeOffset? From, DateTimeOffset? To) : IQuery<List<CalendarEventResponse>>;
