namespace CampusApi.Api.Features.Conversations.Dtos;

public record SendMessageRequest(string? Body, Guid? ReplyToMessageId = null, Guid? AttachmentFileId = null);
