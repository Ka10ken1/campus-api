using CampusApi.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.IntegrationTests.Database;

[Collection(ApiCollection.Name)]
public class MigrationTests(ApiFixture api)
{
    [Fact]
    public async Task All_migrations_apply_to_an_empty_database()
    {
        var pending = await api.UseDbAsync(db => db.Database.GetPendingMigrationsAsync());

        Assert.Empty(pending);
    }

    [Theory]
    [InlineData("ux_connection_requests_pair")]
    [InlineData("ux_enrollments_user_id_active")]
    [InlineData("ix_conversations_direct_key")]
    [InlineData("ix_device_tokens_installation_id")]
    [InlineData("ix_device_tokens_token")]
    public async Task The_unique_indexes_exist(string indexName)
    {
        var exists = await api.UseDbAsync(db => db.Database
            .SqlQuery<int>($"select count(*)::int as \"Value\" from pg_indexes where indexname = {indexName}")
            .SingleAsync());

        Assert.Equal(1, exists);
    }

    [Theory]
    [InlineData("outbox_messages")]
    [InlineData("outbox_states")]
    [InlineData("inbox_states")]
    [InlineData("device_tokens")]
    [InlineData("user_reports")]
    public async Task The_new_tables_exist(string tableName)
    {
        var exists = await api.UseDbAsync(db => db.Database
            .SqlQuery<int>($"select count(*)::int as \"Value\" from information_schema.tables where table_name = {tableName}")
            .SingleAsync());

        Assert.Equal(1, exists);
    }
}
