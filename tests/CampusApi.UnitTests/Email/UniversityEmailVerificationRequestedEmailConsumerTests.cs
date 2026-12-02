using CampusApi.Worker.Features.UniversityEmails;
using CampusApi.Messaging.Contracts;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.Email;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusApi.UnitTests.Email;

public class UniversityEmailVerificationRequestedEmailConsumerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);

    private readonly RecordingEmailSender _emailSender = new();

    private UniversityEmailVerificationRequestedEmailConsumer Consumer =>
        new(_emailSender, new FixedTimeProvider(Now), NullLogger<UniversityEmailVerificationRequestedEmailConsumer>.Instance);

    private static UniversityEmailVerificationRequestedMessage EventExpiringAt(DateTimeOffset codeExpiresAt) => new()
    {
        Email = "nino@tsu.edu.ge",
        Code = "123456",
        CodeExpiresAt = codeExpiresAt
    };

    [Fact]
    public async Task Sends_the_code_to_the_university_address()
    {
        await Consumer.Consume(TestConsumeContext.For(EventExpiringAt(Now.AddMinutes(15))));

        var email = Assert.Single(_emailSender.Sent);
        Assert.Equal("nino@tsu.edu.ge", email.To);
        Assert.Equal("Your Campus verification code", email.Subject);
        Assert.Contains("123456", email.Body);
    }

    [Fact]
    public async Task Says_how_long_the_code_is_still_valid()
    {
        await Consumer.Consume(TestConsumeContext.For(EventExpiringAt(Now.AddMinutes(9).AddSeconds(20))));

        Assert.Contains("10 minutes", Assert.Single(_emailSender.Sent).Body);
    }

    [Fact]
    public async Task Does_not_send_a_code_that_has_already_expired()
    {
        await Consumer.Consume(TestConsumeContext.For(EventExpiringAt(Now.AddMinutes(-1))));

        Assert.Empty(_emailSender.Sent);
    }

    [Fact]
    public async Task Does_not_send_a_code_with_less_than_a_minute_left()
    {
        await Consumer.Consume(TestConsumeContext.For(EventExpiringAt(Now.AddSeconds(40))));

        Assert.Empty(_emailSender.Sent);
    }
}
