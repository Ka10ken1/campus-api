namespace CampusApi.Api.Common.Push;

public record PushMessage(string Channel, string Title, string Body, IReadOnlyDictionary<string, string> Data);
