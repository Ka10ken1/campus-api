using CampusApi.Data.Enums.Moderation;

namespace CampusApi.Api.Features.Reports.Dtos;

public record CreateReportRequest(
    Guid? UserId,
    Guid? MessageId,
    UserReportReasonEnum Reason,
    string? Details);
