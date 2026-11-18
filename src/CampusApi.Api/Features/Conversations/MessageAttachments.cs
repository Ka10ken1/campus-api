using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Storage;

namespace CampusApi.Api.Features.Conversations;

public static class MessageAttachments
{
    public static MessageResponse WithSignedAttachment(this MessageResponse message, IFileStorage fileStorage)
    {
        if (message.Attachment is not { } attachment)
        {
            return message;
        }

        return message with
        {
            Attachment = attachment with
            {
                Url = fileStorage.CreateDownloadUrl(FileBucketKeys.ChatFiles, attachment.StorageKey, attachment.FileName)
            }
        };
    }
}
