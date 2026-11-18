using CampusApi.Messaging.Contracts;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.Email;

namespace CampusApi.UnitTests.Email;

public class UniversityEmailVerificationRequestedEmailConsumerTests
{
    private readonly RecordingEmailSender _emailSender = new();

    private UniversityEmailVerificationRequestedMessage Event => new()
    {
        Email = "nino@tsu.edu.ge",
        Code = "123456",
        CodeLifetimeMinutes = 15
    };

    [Fact]
    public async Task Sends_the_code_to_the_university_address()
    {
        await new UniversityEmailVerificationRequestedEmailConsumer(_emailSender).Consume(TestConsumeContext.For(Event));

        var email = Assert.Single(_emailSender.Sent);
        Assert.Equal("nino@tsu.edu.ge", email.To);
        Assert.Equal("Your Campus verification code", email.Subject);
        Assert.Contains("123456", email.Body);
    }

    [Fact]
    public async Task Says_how_long_the_code_is_valid()
    {
        await new UniversityEmailVerificationRequestedEmailConsumer(_emailSender).Consume(TestConsumeContext.For(Event));

        Assert.Contains("15 minutes", Assert.Single(_emailSender.Sent).Body);
    }
}
