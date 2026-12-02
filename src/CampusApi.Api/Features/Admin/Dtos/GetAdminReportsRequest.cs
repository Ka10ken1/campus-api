using CampusApi.Data.Enums.Moderation;

namespace CampusApi.Api.Features.Admin.Dtos;

public record GetAdminReportsRequest
{
    public UserReportStatusEnum Status { get; init; } = UserReportStatusEnum.Open;
    public Guid? ReportedUserId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
