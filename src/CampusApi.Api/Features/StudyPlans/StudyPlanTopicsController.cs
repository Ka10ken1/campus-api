using CampusApi.Api.Features.StudyPlans.AddStudyPlanAttachment;
using CampusApi.Api.Features.StudyPlans.CreateStudyPlanTopic;
using CampusApi.Api.Features.StudyPlans.DeleteStudyPlanAttachment;
using CampusApi.Api.Features.StudyPlans.DeleteStudyPlanTopic;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Api.Features.StudyPlans.ReorderStudyPlanTopics;
using CampusApi.Api.Features.StudyPlans.UpdateStudyPlanTopic;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.StudyPlans;

[Authorize]
[ApiController]
[Route("study-plans/{planId:guid}/topics")]
public class StudyPlanTopicsController(
    ISender sender
) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<StudyPlanTopicResponse>> CreateTopic(Guid planId, SaveStudyPlanTopicRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateStudyPlanTopicCommand(planId, request.Title, request.Notes, request.Confidence, request.EstimatedMinutes);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPut("{topicId:guid}")]
    public async Task<ActionResult<StudyPlanTopicResponse>> UpdateTopic(Guid planId, Guid topicId, SaveStudyPlanTopicRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateStudyPlanTopicCommand(planId, topicId, request.Title, request.Notes, request.Confidence, request.EstimatedMinutes);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{topicId:guid}")]
    public async Task<IActionResult> DeleteTopic(Guid planId, Guid topicId, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteStudyPlanTopicCommand(planId, topicId), cancellationToken);

        return NoContent();
    }

    [HttpPut("order")]
    public async Task<IActionResult> ReorderTopics(Guid planId, ReorderStudyPlanItemsRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReorderStudyPlanTopicsCommand(planId, request.Ids), cancellationToken);

        return NoContent();
    }

    [HttpPost("{topicId:guid}/attachments")]
    public async Task<ActionResult<StudyPlanAttachmentResponse>> AddAttachment(Guid planId, Guid topicId, AddStudyPlanAttachmentRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new AddStudyPlanAttachmentCommand(planId, topicId, request.FileId), cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{topicId:guid}/attachments/{attachmentId:guid}")]
    public async Task<IActionResult> DeleteAttachment(Guid planId, Guid topicId, Guid attachmentId, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteStudyPlanAttachmentCommand(planId, topicId, attachmentId), cancellationToken);

        return NoContent();
    }
}
