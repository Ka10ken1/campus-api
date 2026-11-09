using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Reports.Dtos;

public record CreateReportRequest(
    Guid? UserId,
    Guid? MessageId,
    UserReportReason Reason,
    string? Details);
