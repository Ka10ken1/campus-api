using CampusApi.Api.Common.Cqrs;
using CampusApi.Data.Enums.Moderation;
using MediatR;

namespace CampusApi.Api.Features.Reports.CreateReport;

public record CreateReportCommand(
    Guid? UserId,
    Guid? MessageId,
    UserReportReasonEnum Reason,
    string? Details) : ICommand<Unit>;
