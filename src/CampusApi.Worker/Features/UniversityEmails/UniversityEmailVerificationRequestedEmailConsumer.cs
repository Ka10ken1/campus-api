using CampusApi.Worker.Email;
using MassTransit;
using CampusApi.Messaging.Contracts;

namespace CampusApi.Worker.Features.UniversityEmails;

public class UniversityEmailVerificationRequestedEmailConsumer(
    IEmailSender emailSender,
    TimeProvider timeProvider,
    ILogger<UniversityEmailVerificationRequestedEmailConsumer> logger
) : IConsumer<UniversityEmailVerificationRequestedMessage>
{
    public Task Consume(ConsumeContext<UniversityEmailVerificationRequestedMessage> context)
    {
        var universityEmailVerificationRequested = context.Message;
        var cancellationToken = context.CancellationToken;

        var remaining = universityEmailVerificationRequested.CodeExpiresAt - timeProvider.GetUtcNow();

        if (remaining < TimeSpan.FromMinutes(1))
        {
            logger.LogWarning("Skipped a verification email because its code expired before it could be sent.");

            return Task.CompletedTask;
        }

        var minutes = (int)Math.Ceiling(remaining.TotalMinutes);

        var body = $"Your Campus verification code is {universityEmailVerificationRequested.Code}.{Environment.NewLine}"
            + $"It expires in {minutes} minutes. If you didn't request it, you can ignore this email.";

        return emailSender.SendAsync(universityEmailVerificationRequested.Email, "Your Campus verification code", body, cancellationToken);
    }
}
