using System.Threading.Channels;

namespace CampusApi.Api.Common.Push;

public record PushRequest(IReadOnlyCollection<Guid> UserIds, PushMessage Message);

public class PushQueue : IPushSender
{
    private readonly Channel<PushRequest> _channel = Channel.CreateBounded<PushRequest>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public ChannelReader<PushRequest> Reader => _channel.Reader;

    public void Enqueue(IReadOnlyCollection<Guid> userIds, PushMessage message)
    {
        if (userIds.Count == 0)
        {
            return;
        }

        _channel.Writer.TryWrite(new PushRequest(userIds, message));
    }
}
