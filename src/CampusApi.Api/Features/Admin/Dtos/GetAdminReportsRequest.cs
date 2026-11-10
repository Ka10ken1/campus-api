using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Admin.Dtos;

public record GetAdminReportsRequest
{
    public UserReportStatus Status { get; init; } = UserReportStatus.Open;
    public Guid? ReportedUserId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
