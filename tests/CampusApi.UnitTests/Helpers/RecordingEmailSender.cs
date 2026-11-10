using CampusApi.Worker.Email;

namespace CampusApi.UnitTests.Helpers;

public class RecordingEmailSender : IEmailSender
{
    public record SentEmail(string To, string Subject, string Body);

    public List<SentEmail> Sent { get; } = [];

    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        Sent.Add(new SentEmail(to, subject, body));

        return Task.CompletedTask;
    }
}
