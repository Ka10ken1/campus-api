using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Api.Features.StudyPlans.ArchiveStudyPlan;
using CampusApi.Api.Features.StudyPlans.CompleteStudyPlan;
using CampusApi.Api.Features.StudyPlans.CreateStudyPlan;
using CampusApi.Api.Features.StudyPlans.DeleteStudyPlan;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Api.Features.StudyPlans.GetStudyPlan;
using CampusApi.Api.Features.StudyPlans.GetStudyPlans;
using CampusApi.Api.Features.StudyPlans.RestoreStudyPlan;
using CampusApi.Api.Features.StudyPlans.UpdateStudyPlan;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.StudyPlans;

[Authorize]
[ApiController]
[Route("study-plans")]
public class StudyPlansController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StudyPlanResponse>>> GetStudyPlans([FromQuery] GetStudyPlansRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetStudyPlansQuery(request.Status), cancellationToken);

        return Ok(response);
    }

    [HttpGet("{planId:guid}")]
    public async Task<ActionResult<StudyPlanDetailsResponse>> GetStudyPlan(Guid planId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetStudyPlanQuery(planId), cancellationToken);

        return Ok(response);
    }

    [ServiceTierLimit(FeatureEnum.ActiveStudyPlans)]
    [HttpPost]
    public async Task<ActionResult<StudyPlanResponse>> CreateStudyPlan(SaveStudyPlanRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateStudyPlanCommand(
            request.Kind,
            request.Title,
            request.Notes,
            request.ExamDate,
            request.StudyWeekdays,
            request.MinutesPerDay,
            request.TimeZoneId,
            request.ReminderTime);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPut("{planId:guid}")]
    public async Task<ActionResult<StudyPlanResponse>> UpdateStudyPlan(Guid planId, SaveStudyPlanRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateStudyPlanCommand(
            planId,
            request.Kind,
            request.Title,
            request.Notes,
            request.ExamDate,
            request.StudyWeekdays,
            request.MinutesPerDay,
            request.TimeZoneId,
            request.ReminderTime);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPost("{planId:guid}/complete")]
    public async Task<ActionResult<StudyPlanResponse>> CompleteStudyPlan(Guid planId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new CompleteStudyPlanCommand(planId), cancellationToken);

        return Ok(response);
    }

    [HttpPost("{planId:guid}/archive")]
    public async Task<ActionResult<StudyPlanResponse>> ArchiveStudyPlan(Guid planId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new ArchiveStudyPlanCommand(planId), cancellationToken);

        return Ok(response);
    }

    [ServiceTierLimit(FeatureEnum.ActiveStudyPlans)]
    [HttpPost("{planId:guid}/restore")]
    public async Task<ActionResult<StudyPlanResponse>> RestoreStudyPlan(Guid planId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new RestoreStudyPlanCommand(planId), cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{planId:guid}")]
    public async Task<IActionResult> DeleteStudyPlan(Guid planId, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteStudyPlanCommand(planId), cancellationToken);

        return NoContent();
    }
}
