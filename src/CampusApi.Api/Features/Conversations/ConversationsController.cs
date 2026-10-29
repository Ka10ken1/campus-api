using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.Conversations.GetConversation;
using CampusApi.Api.Features.Conversations.GetConversations;
using CampusApi.Api.Features.Conversations.GetMessages;
using CampusApi.Api.Features.Conversations.MarkConversationRead;
using CampusApi.Api.Features.Conversations.SendMessage;
using CampusApi.Api.Features.Conversations.StartConversation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Conversations;

[Authorize]
[ApiController]
[Route("conversations")]
public class ConversationsController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ConversationResponse>>> GetConversations(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetConversationsQuery(), cancellationToken);

        return Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult<ConversationResponse>> StartConversation(StartConversationRequest request, CancellationToken cancellationToken)
    {
        var conversationId = await sender.Send(new StartConversationCommand(request.UserId), cancellationToken);

        var response = await sender.Send(new GetConversationQuery(conversationId), cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationResponse>> GetConversation(Guid id, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetConversationQuery(id), cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<MessagesResponse>> GetMessages(Guid id, [FromQuery] GetMessagesRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetMessagesQuery(id, request.Before, request.Limit), cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<MessageResponse>> SendMessage(Guid id, SendMessageRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new SendMessageCommand(id, request.Body), cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new MarkConversationReadCommand(id), cancellationToken);

        return NoContent();
    }
}
