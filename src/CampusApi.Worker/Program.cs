using CampusApi.Data;
using CampusApi.Messaging;
using CampusApi.Messaging.Events;
using CampusApi.Observability;
using CampusApi.Worker.Observability;
using CampusApi.Worker.Email;
using CampusApi.Worker.Events;
using CampusApi.Worker.PushNotifications.Consumers;
using CampusApi.Worker.PushNotifications;
using Hangfire;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Hangfire.PostgreSql;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("campus-worker", HangfireMetrics.MeterName);
builder.Services.AddHealthChecks().AddDbContextCheck<CampusDbContext>("database");
builder.Services.AddSingleton<HangfireMetrics>();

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
builder.Services.AddEmail(builder.Configuration);
builder.Services.AddPushNotifications(builder.Configuration);
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddEventConsumer<MessageSent, MessageSentPushConsumer>();
    bus.AddEventConsumer<ConnectionRequestSent, ConnectionRequestSentPushConsumer>();
    bus.AddEventConsumer<ConnectionRequestAccepted, ConnectionRequestAcceptedPushConsumer>();
    bus.AddEventConsumer<StudySessionInvited, StudySessionInvitedPushConsumer>();
    bus.AddEventConsumer<UniversityEmailVerificationRequested, UniversityEmailVerificationRequestedEmailConsumer>();
});

var app = builder.Build();

app.Services.GetRequiredService<HangfireMetrics>();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

await app.RunAsync();
