using CampusApi.Api.Common.Paging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Api.Features.Admin.GetAdminReports;
using CampusApi.Api.Features.Admin.ResolveReport;
using CampusApi.Api.Features.Admin.SuspendUser;
using CampusApi.Api.Features.Admin.UnsuspendUser;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Admin;

[Authorize(Policy = AdminPolicy.Name)]
[ApiController]
[Route("admin")]
public class AdminController(
    ISender sender
) : ControllerBase
{
    [HttpGet("reports")]
    public async Task<ActionResult<PagedResponse<AdminReportResponse>>> GetReports([FromQuery] GetAdminReportsRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetAdminReportsQuery(request.Status, request.ReportedUserId, request.Page, request.PageSize), cancellationToken);

        return Ok(response);
    }

    [HttpPost("reports/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveReport(Guid id, ResolveReportRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ResolveReportCommand(id, request.Resolution, request.Note), cancellationToken);

        return NoContent();
    }

    [HttpPost("users/{id:guid}/suspend")]
    public async Task<IActionResult> SuspendUser(Guid id, SuspendUserRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new SuspendUserCommand(id, request.Note), cancellationToken);

        return NoContent();
    }

    [HttpPost("users/{id:guid}/unsuspend")]
    public async Task<IActionResult> UnsuspendUser(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new UnsuspendUserCommand(id), cancellationToken);

        return NoContent();
    }
}
