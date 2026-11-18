using CampusApi.Api.Features.Conversations.DeleteMessage;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Api.Features.Conversations.EditMessage;
using CampusApi.Api.Features.Conversations.GetConversation;
using CampusApi.Api.Features.Conversations.GetConversations;
using CampusApi.Api.Features.Conversations.GetMessages;
using CampusApi.Api.Features.Conversations.MarkConversationRead;
using CampusApi.Api.Features.Conversations.RemoveMessageReaction;
using CampusApi.Api.Features.Conversations.SendMessage;
using CampusApi.Api.Features.Conversations.SetMessageReaction;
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
        var response = await sender.Send(new SendMessageCommand(id, request.Body, request.ReplyToMessageId, request.AttachmentFileId), cancellationToken);

        return Ok(response);
    }

    [HttpPut("{id:guid}/messages/{messageId:guid}")]
    public async Task<ActionResult<MessageResponse>> EditMessage(Guid id, Guid messageId, EditMessageRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new EditMessageCommand(id, messageId, request.Body), cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:guid}/messages/{messageId:guid}")]
    public async Task<ActionResult<MessageResponse>> DeleteMessage(Guid id, Guid messageId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new DeleteMessageCommand(id, messageId), cancellationToken);

        return Ok(response);
    }

    [HttpPut("{id:guid}/messages/{messageId:guid}/reaction")]
    public async Task<ActionResult<MessageResponse>> SetReaction(Guid id, Guid messageId, SetReactionRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new SetMessageReactionCommand(id, messageId, request.Reaction), cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:guid}/messages/{messageId:guid}/reaction")]
    public async Task<ActionResult<MessageResponse>> RemoveReaction(Guid id, Guid messageId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new RemoveMessageReactionCommand(id, messageId), cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new MarkConversationReadCommand(id), cancellationToken);

        return NoContent();
    }
}
