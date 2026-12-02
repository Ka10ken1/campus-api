using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data.Enums.Moderation;

namespace CampusApi.Api.Features.Admin.GetAdminReports;

public record GetAdminReportsQuery(UserReportStatusEnum Status, Guid? ReportedUserId, int Page, int PageSize) : IQuery<PagedResponse<AdminReportResponse>>;
