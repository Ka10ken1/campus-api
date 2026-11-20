using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CampusApi.Data;

public static class DatabaseConnectionString
{
    public static string Get(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        var password = configuration["Database:Password"];

        if (string.IsNullOrEmpty(password))
        {
            return connectionString;
        }

        return new NpgsqlConnectionStringBuilder(connectionString) { Password = password }.ConnectionString;
    }
}
