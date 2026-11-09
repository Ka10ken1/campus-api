using RabbitMQ.Client;

namespace CampusApi.Messaging;

public class RabbitMqOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);

    public ConnectionFactory CreateFactory(string clientName)
    {
        return new ConnectionFactory
        {
            HostName = Host,
            Port = Port,
            UserName = UserName,
            Password = Password,
            VirtualHost = VirtualHost,
            ClientProvidedName = clientName,
            AutomaticRecoveryEnabled = false
        };
    }
}
