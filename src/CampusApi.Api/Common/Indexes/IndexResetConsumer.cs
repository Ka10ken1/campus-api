using CampusApi.Messaging.Contracts;
using MassTransit;

namespace CampusApi.Api.Common.Indexes;

public class IndexResetConsumer(IndexProvider indexProvider) : IConsumer<IndexResetMessage>
{
    public static readonly string InstanceId = Guid.NewGuid().ToString("N");

    public Task Consume(ConsumeContext<IndexResetMessage> context)
    {
        indexProvider.Get(context.Message.Index).Reset();

        return Task.CompletedTask;
    }
}
