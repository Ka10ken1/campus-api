using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Enrollments.EndEnrollment;

public class EndEnrollmentHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<EndEnrollmentCommand, Unit>
{
    public async Task<Unit> Handle(EndEnrollmentCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var enrollment = await dbContext.Enrollments
            .SingleOrDefaultAsync(x => x.Id == command.EnrollmentId && x.UserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(enrollment, nameof(Enrollment), command.EnrollmentId);

        if (enrollment.EndedAt is not null)
        {
            throw new ConflictException("This enrollment has already ended.");
        }

        enrollment.EndedAt = timeProvider.GetUtcNow();

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
