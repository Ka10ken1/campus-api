using CampusApi.Data;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CampusApi.UnitTests.Data;

public class DatabaseConnectionStringTests
{
    private static IConfiguration Configuration(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.Select(x => new KeyValuePair<string, string?>(x.Key, x.Value))).Build();

    [Fact]
    public void The_password_from_its_own_setting_is_added_to_the_connection_string()
    {
        var configuration = Configuration(
            ("ConnectionStrings:Default", "Host=postgres;Database=campus;Username=campus"),
            ("Database:Password", "s3cret;with=chars"));

        var builder = new NpgsqlConnectionStringBuilder(DatabaseConnectionString.Get(configuration));

        Assert.Equal("postgres", builder.Host);
        Assert.Equal("campus", builder.Username);
        Assert.Equal("s3cret;with=chars", builder.Password);
    }

    [Fact]
    public void The_password_setting_replaces_one_already_in_the_connection_string()
    {
        var configuration = Configuration(
            ("ConnectionStrings:Default", "Host=postgres;Username=campus;Password=old"),
            ("Database:Password", "new"));

        Assert.Equal("new", new NpgsqlConnectionStringBuilder(DatabaseConnectionString.Get(configuration)).Password);
    }

    [Fact]
    public void Without_a_password_setting_the_connection_string_is_used_as_it_is()
    {
        const string connectionString = "Host=localhost;Database=campus;Username=dev;Password=dev";

        Assert.Equal(connectionString, DatabaseConnectionString.Get(Configuration(("ConnectionStrings:Default", connectionString))));
    }

    [Fact]
    public void A_missing_connection_string_fails_clearly()
    {
        Assert.Throws<InvalidOperationException>(() => DatabaseConnectionString.Get(Configuration()));
    }
}
