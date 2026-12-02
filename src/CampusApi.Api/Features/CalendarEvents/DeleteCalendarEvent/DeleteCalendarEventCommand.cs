using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.CalendarEvents.DeleteCalendarEvent;

public record DeleteCalendarEventCommand(Guid EventId) : ICommand<Unit>;
