using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.StudyPlans.CreateStudyPlanEntry;
using CampusApi.Api.Features.StudyPlans.DeleteStudyPlanEntry;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Api.Features.StudyPlans.GetStudyPlanEntries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.StudyPlans;

[Authorize]
[ApiController]
[Route("study-plans/{planId:guid}/entries")]
public class StudyPlanEntriesController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<StudyPlanEntryResponse>>> GetEntries(Guid planId, [FromQuery] GetStudyPlanEntriesRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetStudyPlanEntriesQuery(planId, request.Page, request.PageSize), cancellationToken);

        return Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult<StudyPlanEntryResponse>> CreateEntry(Guid planId, CreateStudyPlanEntryRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new CreateStudyPlanEntryCommand(planId, request.StudiedOn, request.Minutes, request.TopicIds), cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{entryId:guid}")]
    public async Task<IActionResult> DeleteEntry(Guid planId, Guid entryId, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteStudyPlanEntryCommand(planId, entryId), cancellationToken);

        return NoContent();
    }
}
