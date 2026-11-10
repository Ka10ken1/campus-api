namespace CampusApi.Messaging;

public interface IEventConsumer<in TEvent> where TEvent : class
{
    Task ConsumeAsync(TEvent message, CancellationToken cancellationToken);
}
