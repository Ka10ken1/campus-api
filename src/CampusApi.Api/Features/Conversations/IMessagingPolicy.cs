namespace CampusApi.Api.Features.Conversations;

public interface IMessagingPolicy
{
    // False when either user blocked the other, or the recipient's message permission doesn't allow the sender.
    Task<bool> CanMessageAsync(Guid senderId, Guid recipientId, CancellationToken cancellationToken);
}
