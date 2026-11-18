using MassTransit;
using NSubstitute;

namespace CampusApi.UnitTests.Helpers;

public static class TestConsumeContext
{
    public static ConsumeContext<T> For<T>(T message) where T : class
    {
        var context = Substitute.For<ConsumeContext<T>>();
        context.Message.Returns(message);
        context.CancellationToken.Returns(CancellationToken.None);

        return context;
    }
}
