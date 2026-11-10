using System.Text.Json;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Infrastructure;

public static class OutboxAssertions
{
    public static Task<List<OutboxMessage>> OutboxMessagesAsync(this ApiFixture api, string eventName, string containing)
    {
        return api.UseDbAsync(db => db.Set<OutboxMessage>()
            .Where(x => x.MessageType.Contains(eventName) && x.Body.Contains(containing))
            .ToListAsync());
    }

    public static JsonElement Message(this OutboxMessage outboxMessage)
    {
        return JsonDocument.Parse(outboxMessage.Body).RootElement.GetProperty("message").Clone();
    }
}
