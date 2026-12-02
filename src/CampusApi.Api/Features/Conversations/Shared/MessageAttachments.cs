using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Storage;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Conversations.Shared;

public static class MessageAttachments
{
    public static MessageResponse WithSignedAttachment(this MessageResponse message, IFileService fileService)
    {
        if (message.Attachment is not { } attachment)
        {
            return message;
        }

        return message with
        {
            Attachment = attachment with
            {
                Url = fileService.CreateDownloadUrl(FileBucketKeys.ChatFiles, attachment.StorageKey, attachment.FileName)
            }
        };
    }
}
