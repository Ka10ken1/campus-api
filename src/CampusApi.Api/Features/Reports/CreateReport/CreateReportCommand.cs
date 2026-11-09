using CampusApi.Api.Common.Messaging;
using CampusApi.Data.Enums;
using MediatR;

namespace CampusApi.Api.Features.Reports.CreateReport;

public record CreateReportCommand(
    Guid? UserId,
    Guid? MessageId,
    UserReportReason Reason,
    string? Details) : ICommand<Unit>;
