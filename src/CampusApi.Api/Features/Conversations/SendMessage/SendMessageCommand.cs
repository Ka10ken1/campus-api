using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.SendMessage;

public record SendMessageCommand(Guid ConversationId, string? Body, Guid? ReplyToMessageId = null, Guid? AttachmentFileId = null) : ICommand<MessageResponse>;
