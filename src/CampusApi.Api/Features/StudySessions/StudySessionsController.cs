using CampusApi.Api.Common.RateLimiting;
using CampusApi.Api.Features.StudySessions.CancelStudySession;
using CampusApi.Api.Features.StudySessions.CreateStudySession;
using CampusApi.Api.Features.StudySessions.Dtos;
using CampusApi.Api.Features.StudySessions.GetConversationStudySessions;
using CampusApi.Api.Features.StudySessions.GetStudySession;
using CampusApi.Api.Features.StudySessions.GetStudySessionInvitations;
using CampusApi.Api.Features.StudySessions.RespondToStudySession;
using CampusApi.Api.Features.StudySessions.UpdateStudySession;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CampusApi.Api.Features.StudySessions;

[Authorize]
[ApiController]
[Route("study-sessions")]
public class StudySessionsController(
    ISender sender
) : ControllerBase
{
    [EnableRateLimiting(nameof(RateLimitPolicy.Scheduling))]
    [HttpPost]
    public async Task<ActionResult<StudySessionResponse>> CreateStudySession(CreateStudySessionRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateStudySessionCommand(
            request.ConversationId,
            request.Title,
            request.Location,
            request.OnlineUrl,
            request.StartsAt,
            request.EndsAt,
            request.InviteeIds);

        var sessionId = await sender.Send(command, cancellationToken);

        var response = await sender.Send(new GetStudySessionQuery(sessionId), cancellationToken);

        return Ok(response);
    }

    [HttpGet("invitations")]
    public async Task<ActionResult<List<StudySessionResponse>>> GetInvitations(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetStudySessionInvitationsQuery(), cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudySessionResponse>> GetStudySession(Guid id, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetStudySessionQuery(id), cancellationToken);

        return Ok(response);
    }

    [HttpGet("~/conversations/{conversationId:guid}/study-sessions")]
    public async Task<ActionResult<List<StudySessionResponse>>> GetConversationStudySessions(Guid conversationId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetConversationStudySessionsQuery(conversationId), cancellationToken);

        return Ok(response);
    }

    [EnableRateLimiting(nameof(RateLimitPolicy.Scheduling))]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<StudySessionResponse>> UpdateStudySession(Guid id, UpdateStudySessionRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateStudySessionCommand(id, request.Title, request.Location, request.OnlineUrl, request.StartsAt, request.EndsAt);

        await sender.Send(command, cancellationToken);

        var response = await sender.Send(new GetStudySessionQuery(id), cancellationToken);

        return Ok(response);
    }

    [HttpPatch("{id:guid}/cancel")]
    public async Task<IActionResult> CancelStudySession(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new CancelStudySessionCommand(id), cancellationToken);

        return NoContent();
    }

    [HttpPut("{id:guid}/rsvp")]
    public async Task<ActionResult<StudySessionResponse>> RespondToStudySession(Guid id, RespondToStudySessionRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new RespondToStudySessionCommand(id, request.Status), cancellationToken);

        var response = await sender.Send(new GetStudySessionQuery(id), cancellationToken);

        return Ok(response);
    }
}
