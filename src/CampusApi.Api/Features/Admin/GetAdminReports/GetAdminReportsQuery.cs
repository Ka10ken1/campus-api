using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data.Enums;

namespace CampusApi.Api.Features.Admin.GetAdminReports;

public record GetAdminReportsQuery(UserReportStatus Status, Guid? ReportedUserId, int Page, int PageSize) : IQuery<PagedResponse<AdminReportResponse>>;
