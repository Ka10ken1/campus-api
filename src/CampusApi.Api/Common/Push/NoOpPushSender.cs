namespace CampusApi.Api.Common.Push;

public class NoOpPushSender : IPushSender
{
    public void Enqueue(IReadOnlyCollection<Guid> userIds, PushMessage message)
    {
    }
}
