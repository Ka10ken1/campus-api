using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.CalendarEvents.DeleteCalendarEvent;

public class DeleteCalendarEventHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : ICommandHandler<DeleteCalendarEventCommand, Unit>
{
    public async Task<Unit> Handle(DeleteCalendarEventCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var calendarEvent = await dbContext.CalendarEvents
            .SingleOrDefaultAsync(x => x.Id == command.EventId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(calendarEvent, nameof(CalendarEvent), command.EventId);

        if (calendarEvent.StudySessionId is not null)
        {
            throw new ConflictException("This event belongs to a study session. Decline the session instead.");
        }

        dbContext.CalendarEvents.Remove(calendarEvent);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
