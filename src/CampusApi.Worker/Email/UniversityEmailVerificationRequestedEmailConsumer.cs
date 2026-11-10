using CampusApi.Messaging;
using CampusApi.Messaging.Events;

namespace CampusApi.Worker.Email;

public class UniversityEmailVerificationRequestedEmailConsumer(IEmailSender emailSender) : IEventConsumer<UniversityEmailVerificationRequested>
{
    public Task ConsumeAsync(UniversityEmailVerificationRequested universityEmailVerificationRequested, CancellationToken cancellationToken)
    {
        var body = $"Your Campus verification code is {universityEmailVerificationRequested.Code}.{Environment.NewLine}"
            + $"It expires in {universityEmailVerificationRequested.CodeLifetimeMinutes} minutes. If you didn't request it, you can ignore this email.";

        return emailSender.SendAsync(universityEmailVerificationRequested.Email, "Your Campus verification code", body, cancellationToken);
    }
}
