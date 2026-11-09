namespace CampusApi.Worker.PushNotifications;

public record PushMessage(string Channel, string Title, string Body, IReadOnlyDictionary<string, string> Data);

public record PushNotification(IReadOnlyCollection<Guid> UserIds, PushMessage Message);
