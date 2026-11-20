using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Reports.CreateReport;

public class CreateReportHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<CreateReportCommand, Unit>
{
    private const int DetailsMaxLength = 1000;

    public async Task<Unit> Handle(CreateReportCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var details = command.Details?.Trim();

        if (!Enum.IsDefined(command.Reason))
        {
            throw new BadRequestException("Invalid report reason.");
        }

        if (details?.Length > DetailsMaxLength)
        {
            throw new BadRequestException($"Details must be at most {DetailsMaxLength} characters.");
        }

        Guid reportedUserId;
        string? messageBody = null;

        if (command.MessageId is { } messageId)
        {
            var message = await dbContext.Messages
                .Where(x => x.Id == messageId
                            && x.Conversation!.Participants.Any(p => p.UserId == userId))
                .Select(x => new { x.SenderUserId, x.Body, x.DeletedAt })
                .SingleOrDefaultAsync(cancellationToken);

            EntityNotFoundException.ThrowIfNull(message, nameof(Message), messageId);

            if (message.DeletedAt is not null)
            {
                throw new ConflictException("This message was deleted.");
            }

            reportedUserId = message.SenderUserId;
            messageBody = message.Body;
        }
        else if (command.UserId is { } targetId)
        {
            var userExists = await dbContext.Users.AnyAsync(x => x.Id == targetId, cancellationToken);

            if (!userExists)
            {
                EntityNotFoundException.Throw(nameof(User), targetId);
            }

            reportedUserId = targetId;
        }
        else
        {
            throw new BadRequestException("Specify a user or a message to report.");
        }

        if (reportedUserId == userId)
        {
            throw new BadRequestException("You can't report yourself.");
        }

        var alreadyReported = await dbContext.UserReports.AnyAsync(x =>
            x.ReporterUserId == userId
            && x.ReportedUserId == reportedUserId
            && x.MessageId == command.MessageId
            && x.Status == UserReportStatus.Open, cancellationToken);

        if (alreadyReported)
        {
            return Unit.Value;
        }

        var now = timeProvider.GetUtcNow();

        dbContext.UserReports.Add(new UserReport
        {
            Id = Guid.CreateVersion7(now),
            ReporterUserId = userId,
            ReportedUserId = reportedUserId,
            MessageId = command.MessageId,
            MessageBody = messageBody,
            Reason = command.Reason,
            Details = string.IsNullOrEmpty(details) ? null : details,
            Status = UserReportStatus.Open,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
