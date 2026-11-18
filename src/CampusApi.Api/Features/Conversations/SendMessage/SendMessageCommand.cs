using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Features.Conversations.Dtos;

namespace CampusApi.Api.Features.Conversations.SendMessage;

public record SendMessageCommand(Guid ConversationId, string? Body, Guid? ReplyToMessageId = null, Guid? AttachmentFileId = null) : ICommand<MessageResponse>;
