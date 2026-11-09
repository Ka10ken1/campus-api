using CampusApi.Data;
using CampusApi.Messaging;
using CampusApi.Worker.PushNotifications;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

if (string.IsNullOrWhiteSpace(builder.Configuration["RabbitMq:Host"]))
{
    throw new InvalidOperationException("'RabbitMq:Host' must be configured.");
}

builder.Services.AddDbContext<CampusDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite())
        .UseSnakeCaseNamingConvention());

builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

builder.Services.AddHangfireServer();
builder.Services.AddPushNotifications(builder.Configuration);
builder.Services.AddQueueConsumer(builder.Configuration);
builder.Services.AddScoped<PushNotificationBuilder>();
builder.Services.AddScoped<PushNotificationJob>();
builder.Services.AddHostedService<PushConsumerService>();

await builder.Build().RunAsync();
