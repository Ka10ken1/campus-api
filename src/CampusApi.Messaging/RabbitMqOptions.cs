namespace CampusApi.Messaging;

public class RabbitMqOptions
{
    public string Host { get; set; } = string.Empty;
    public ushort Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}
