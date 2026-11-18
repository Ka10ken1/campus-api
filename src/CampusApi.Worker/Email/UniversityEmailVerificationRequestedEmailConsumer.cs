using MassTransit;
using CampusApi.Messaging.Contracts;

namespace CampusApi.Worker.Email;

public class UniversityEmailVerificationRequestedEmailConsumer(IEmailSender emailSender) : IConsumer<UniversityEmailVerificationRequestedMessage>
{
    public Task Consume(ConsumeContext<UniversityEmailVerificationRequestedMessage> context)
    {
        var universityEmailVerificationRequested = context.Message;
        var cancellationToken = context.CancellationToken;

        var body = $"Your Campus verification code is {universityEmailVerificationRequested.Code}.{Environment.NewLine}"
            + $"It expires in {universityEmailVerificationRequested.CodeLifetimeMinutes} minutes. If you didn't request it, you can ignore this email.";

        return emailSender.SendAsync(universityEmailVerificationRequested.Email, "Your Campus verification code", body, cancellationToken);
    }
}
