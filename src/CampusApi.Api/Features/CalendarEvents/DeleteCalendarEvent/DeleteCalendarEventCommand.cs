using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.CalendarEvents.DeleteCalendarEvent;

public record DeleteCalendarEventCommand(Guid EventId) : ICommand<Unit>;
