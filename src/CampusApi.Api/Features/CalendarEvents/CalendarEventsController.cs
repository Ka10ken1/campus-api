using CampusApi.Api.Common.RateLimiting;
using CampusApi.Api.Features.CalendarEvents.CreateCalendarEvent;
using CampusApi.Api.Features.CalendarEvents.DeleteCalendarEvent;
using CampusApi.Api.Features.CalendarEvents.Dtos;
using CampusApi.Api.Features.CalendarEvents.GetCalendarEvents;
using CampusApi.Api.Features.CalendarEvents.UpdateCalendarEvent;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CampusApi.Api.Features.CalendarEvents;

[Authorize]
[ApiController]
[Route("calendar/events")]
public class CalendarEventsController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CalendarEventResponse>>> GetCalendarEvents([FromQuery] GetCalendarEventsRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetCalendarEventsQuery(request.From, request.To), cancellationToken);

        return Ok(response);
    }

    [EnableRateLimiting(nameof(RateLimitPolicy.Scheduling))]
    [HttpPost]
    public async Task<ActionResult<CalendarEventResponse>> CreateCalendarEvent(CreateCalendarEventRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateCalendarEventCommand(
            request.Title,
            request.Notes,
            request.Location,
            request.StartsAt,
            request.EndsAt,
            request.IsAllDay,
            request.ReminderMinutesBefore);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [EnableRateLimiting(nameof(RateLimitPolicy.Scheduling))]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CalendarEventResponse>> UpdateCalendarEvent(Guid id, UpdateCalendarEventRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateCalendarEventCommand(
            id,
            request.Title,
            request.Notes,
            request.Location,
            request.StartsAt,
            request.EndsAt,
            request.IsAllDay,
            request.ReminderMinutesBefore);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCalendarEvent(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteCalendarEventCommand(id), cancellationToken);

        return NoContent();
    }
}
