namespace CampusApi.Api.Common.Push;

public interface IPushSender
{
    void Enqueue(IReadOnlyCollection<Guid> userIds, PushMessage message);
}
