using CampusApi.Api.Common.Paging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Admin.Dtos;
using CampusApi.Api.Features.Admin.GetAdminReports;
using CampusApi.Api.Features.Admin.GetAdminServiceTiers;
using CampusApi.Api.Features.Admin.GetServiceTierGrants;
using CampusApi.Api.Features.Admin.GrantServiceTier;
using CampusApi.Api.Features.Admin.RevokeServiceTierGrant;
using CampusApi.Api.Features.Admin.ResolveReport;
using CampusApi.Api.Features.Admin.SuspendUser;
using CampusApi.Api.Features.Admin.UnsuspendUser;
using CampusApi.Api.Features.Admin.UpdateServiceTierLimit;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusApi.Data.Enums.ServiceTiers;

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

    [HttpGet("service-tiers")]
    public async Task<ActionResult<List<AdminServiceTierResponse>>> GetServiceTiers(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetAdminServiceTiersQuery(), cancellationToken);

        return Ok(response);
    }

    [HttpPut("service-tiers/{serviceTier}/limits/{feature}")]
    public async Task<ActionResult<AdminServiceTierLimitResponse>> UpdateServiceTierLimit(
        ServiceTierEnum serviceTier,
        FeatureEnum feature,
        UpdateServiceTierLimitRequest request,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new UpdateServiceTierLimitCommand(serviceTier, feature, request.IsEnabled, request.Limit), cancellationToken);

        return Ok(response);
    }

    [HttpGet("users/{id:guid}/service-tier-grants")]
    public async Task<ActionResult<List<AdminServiceTierGrantResponse>>> GetServiceTierGrants(Guid id, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetServiceTierGrantsQuery(id), cancellationToken);

        return Ok(response);
    }

    [HttpPost("users/{id:guid}/service-tier-grants")]
    public async Task<ActionResult<AdminServiceTierGrantResponse>> GrantServiceTier(Guid id, GrantServiceTierRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GrantServiceTierCommand(id, request.ServiceTier, request.EndsAt, request.Note), cancellationToken);

        return Ok(response);
    }

    [HttpPost("users/{id:guid}/service-tier-grants/{grantId:guid}/revoke")]
    public async Task<IActionResult> RevokeServiceTierGrant(Guid id, Guid grantId, RevokeServiceTierGrantRequest? request, CancellationToken cancellationToken)
    {
        await sender.Send(new RevokeServiceTierGrantCommand(id, grantId, request?.Note), cancellationToken);

        return NoContent();
    }
}
