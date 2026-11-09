using CampusApi.Api.Common.RateLimiting;
using CampusApi.Api.Features.Reports.CreateReport;
using CampusApi.Api.Features.Reports.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CampusApi.Api.Features.Reports;

[Authorize]
[ApiController]
[Route("reports")]
public class ReportsController(
    ISender sender
) : ControllerBase
{
    [EnableRateLimiting(nameof(RateLimitPolicy.Reporting))]
    [HttpPost]
    public async Task<IActionResult> CreateReport(CreateReportRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new CreateReportCommand(request.UserId, request.MessageId, request.Reason, request.Details), cancellationToken);

        return NoContent();
    }
}
