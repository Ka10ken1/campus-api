namespace CampusApi.Api.Common.Email;

public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        logger.LogInformation("Email to {To}, subject: {Subject}{NewLine}{Body}", to, subject, Environment.NewLine, body);

        return Task.CompletedTask;
    }
}
