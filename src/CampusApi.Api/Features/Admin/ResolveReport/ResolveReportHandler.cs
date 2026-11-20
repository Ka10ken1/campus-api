using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.ResolveReport;

public class ResolveReportHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<ResolveReportCommand, Unit>
{
    private const int NoteMaxLength = 1000;

    public async Task<Unit> Handle(ResolveReportCommand command, CancellationToken cancellationToken)
    {
        var adminId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();
        var note = command.Note?.Trim();

        if (command.Resolution is not (UserReportStatus.ActionTaken or UserReportStatus.Dismissed))
        {
            throw new BadRequestException("A report can only be resolved as ActionTaken or Dismissed.");
        }

        if (note?.Length > NoteMaxLength)
        {
            throw new BadRequestException($"The note must be at most {NoteMaxLength} characters.");
        }

        var report = await dbContext.UserReports
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Id == command.ReportId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(report, nameof(UserReport), command.ReportId);

        if (report.Status != UserReportStatus.Open)
        {
            throw new ConflictException("This report has already been reviewed.");
        }

        report.Status = command.Resolution;
        report.ReviewedAt = now;
        report.ReviewedByUserId = adminId;
        report.ReviewNote = string.IsNullOrEmpty(note) ? null : note;

        dbContext.AdminActions.Add(new AdminAction
        {
            Id = Guid.CreateVersion7(now),
            AdminUserId = adminId,
            Type = AdminActionType.ResolveReport,
            TargetUserId = report.ReportedUserId,
            ReportId = report.Id,
            Note = report.ReviewNote,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
