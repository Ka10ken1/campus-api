namespace CampusApi.Api.Features.Conversations.Shared;

public interface IMessagingPolicy
{
    // False when either user blocked the other. Connected users can always message; otherwise the recipient's message permission decides.
    Task<bool> CanMessageAsync(Guid senderId, Guid recipientId, CancellationToken cancellationToken);
}
