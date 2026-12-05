using CampusApi.Data.Enums.Users;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Data;
using CampusApi.Data.Enums.Moderation;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Admin.GetAdminReports;

public class GetAdminReportsHandler(
    CampusDbContext dbContext
) : IQueryHandler<GetAdminReportsQuery, PagedResponse<AdminReportResponse>>
{
    private const int MaxPageSize = 50;

    public async Task<PagedResponse<AdminReportResponse>> Handle(GetAdminReportsQuery query, CancellationToken cancellationToken)
    {
        var page = Math.Max(query.Page, 1);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var reports = dbContext.UserReports
            .IgnoreQueryFilters()
            .Where(x => x.Status == query.Status)
            .Where(x => query.ReportedUserId == null || x.ReportedUserId == query.ReportedUserId);

        var ordered = query.Status == UserReportStatusEnum.Open
            ? reports.OrderBy(x => x.CreatedAt)
            : reports.OrderByDescending(x => x.CreatedAt);

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(x => new AdminReportResponse
            {
                Id = x.Id,
                Reporter = new AdminUserResponse { Id = x.ReporterUserId, DisplayName = x.ReporterUser!.DisplayName },
                ReportedUser = new AdminUserResponse { Id = x.ReportedUserId, DisplayName = x.ReportedUser!.DisplayName },
                ReportedUserSuspended = x.ReportedUser.StatusId == UserStatusEnum.Suspended,
                MessageId = x.MessageId,
                MessageBody = x.MessageBody,
                Reason = x.Reason,
                Details = x.Details,
                Status = x.Status,
                CreatedAt = x.CreatedAt,
                ReviewedAt = x.ReviewedAt,
                ReviewedBy = x.ReviewedByUser == null ? null : x.ReviewedByUser.DisplayName,
                ReviewNote = x.ReviewNote
            })
            .ToListAsync(cancellationToken);

        return new PagedResponse<AdminReportResponse>
        {
            Items = items.Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            HasMore = items.Count > pageSize
        };
    }
}
