using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.StudySessions.CancelStudySession;

public class CancelStudySessionHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<CancelStudySessionCommand, Unit>
{
    public async Task<Unit> Handle(CancelStudySessionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var session = await dbContext.StudySessions
            .SingleOrDefaultAsync(x => x.Id == command.SessionId && (x.Conversation!.Participants.Any(p => p.UserId == userId) || x.Participants.Any(p => p.UserId == userId)), cancellationToken);

        EntityNotFoundException.ThrowIfNull(session, nameof(StudySession), command.SessionId);

        if (session.CreatedByUserId != userId)
        {
            throw new ForbiddenException("Only the person who created the session can cancel it.");
        }

        if (session.CanceledAt is not null)
        {
            throw new ConflictException("This session is already canceled.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        session.CanceledAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        await dbContext.CalendarEvents
            .Where(x => x.StudySessionId == session.Id)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Unit.Value;
    }
}
