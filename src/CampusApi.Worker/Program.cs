using CampusApi.Data;
using CampusApi.Messaging;
using CampusApi.Observability;
using CampusApi.Storage;
using CampusApi.Worker.Observability;
using CampusApi.Worker.Features.Auth;
using CampusApi.Worker.Features.CalendarEvents;
using CampusApi.Worker.Features.ConnectionRequests;
using CampusApi.Worker.Features.Conversations;
using CampusApi.Worker.Features.Files;
using CampusApi.Worker.Features.ServiceTiers;
using CampusApi.Worker.Features.StudyPlans;
using CampusApi.Worker.Features.StudySessions;
using CampusApi.Worker.Features.UniversityEmails;
using CampusApi.Worker.Features.Users;
using CampusApi.Worker.Email;
using CampusApi.Worker.PushNotifications;
using Hangfire;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Hangfire.PostgreSql;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddKeyPerFile("/run/secrets", optional: true);

builder.AddObservability("campus-worker", HangfireMetrics.MeterName);
builder.Services.AddHealthChecks().AddDbContextCheck<CampusDbContext>("database");
builder.Services.AddSingleton<HangfireMetrics>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<CalendarReminderJob>();
builder.Services.AddScoped<StudyPlanReminderJob>();
builder.Services.AddScoped<ExpiredRefreshTokensCleanupJob>();
builder.Services.AddScoped<UnverifiedUniversityEmailsCleanupJob>();
builder.Services.AddScoped<AbandonedUploadsCleanupJob>();
builder.Services.AddScoped<FeatureUsageCleanupJob>();
builder.Services.AddScoped<DeletedAccountsCleanupJob>();

var connectionString = DatabaseConnectionString.Get(builder.Configuration);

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
builder.Services.AddFileStorage(builder.Configuration);
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddHangfireConsumers();
    bus.AddConsumer<MessageSentPushConsumer>();
    bus.AddConsumer<ConnectionRequestSentPushConsumer>();
    bus.AddConsumer<ConnectionRequestAcceptedPushConsumer>();
    bus.AddConsumer<StudySessionInvitedPushConsumer>();
    bus.AddConsumer<UniversityEmailVerificationRequestedEmailConsumer>();
});

var app = builder.Build();

app.Services.GetRequiredService<HangfireMetrics>();

var recurringJobs = app.Services.GetRequiredService<IRecurringJobManager>();

recurringJobs.AddOrUpdate<CalendarReminderJob>(CalendarReminderJob.JobId, x => x.RunAsync(CancellationToken.None), Cron.Minutely());
recurringJobs.AddOrUpdate<StudyPlanReminderJob>(StudyPlanReminderJob.JobId, x => x.RunAsync(CancellationToken.None), Cron.Minutely());
recurringJobs.AddOrUpdate<ExpiredRefreshTokensCleanupJob>(ExpiredRefreshTokensCleanupJob.JobId, x => x.RunAsync(CancellationToken.None), Cron.Daily(3));
recurringJobs.AddOrUpdate<UnverifiedUniversityEmailsCleanupJob>(UnverifiedUniversityEmailsCleanupJob.JobId, x => x.RunAsync(CancellationToken.None), Cron.Daily(3, 15));
recurringJobs.AddOrUpdate<AbandonedUploadsCleanupJob>(AbandonedUploadsCleanupJob.JobId, x => x.RunAsync(CancellationToken.None), Cron.Hourly(30));
recurringJobs.AddOrUpdate<FeatureUsageCleanupJob>(FeatureUsageCleanupJob.JobId, x => x.RunAsync(CancellationToken.None), Cron.Daily(3, 30));
recurringJobs.AddOrUpdate<DeletedAccountsCleanupJob>(DeletedAccountsCleanupJob.JobId, x => x.RunAsync(CancellationToken.None), Cron.Daily(4));

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

await app.RunAsync();
