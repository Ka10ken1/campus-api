using CampusApi.Api.Features.Admin.UpdateServiceTierLimit;
using System.Net;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Indexes;
using CampusApi.Messaging;
using CampusApi.Observability;
using CampusApi.Storage;
using MassTransit;
using Hangfire;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Hangfire.PostgreSql;
using CampusApi.Api.Common.OpenApi;
using CampusApi.Api.Common.RateLimiting;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Api.Features.Auth.External;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using CampusApi.Api.Features.StudyPlans.Shared;
using CampusApi.Api.Features.Groups.Shared;
using CampusApi.Api.Features.Files.Shared;
using CampusApi.Api.Features.Conversations.Shared;
using CampusApi.Api.Features.UniversityEmails.Shared;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddKeyPerFile("/run/secrets", optional: true);

builder.AddObservability("campus-api");
builder.Services.AddHealthChecks().AddDbContextCheck<CampusDbContext>("database");

// Add services to the container.

var connectionString = DatabaseConnectionString.Get(builder.Configuration);

builder.Services.AddDbContext<CampusDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite())
        .UseSnakeCaseNamingConvention());

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtOptions = jwtSection.Get<JwtOptions>()
    ?? throw new InvalidOperationException("Configuration section 'Jwt' is missing.");

var jwtSigningKeys = JwtSigningKeys.Create(jwtOptions, builder.Environment.IsDevelopment());

builder.Services.Configure<JwtOptions>(jwtSection);
builder.Services.AddSingleton(jwtSigningKeys);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMemoryCache(options => options.SizeLimit = 2_000_000);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IMessagingPolicy, MessagingPolicy>();
builder.Services.AddSingleton<ServiceTierIndex>();
builder.Services.AddSingleton<IndexProvider>();
builder.Services.AddScoped<IServiceTierLimits, ServiceTierLimits>();

builder.Services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(Program).Assembly));

builder.Services.Configure<GoogleOptions>(builder.Configuration.GetSection("Google"));

builder.Services.AddScoped<IExternalTokenValidator, GoogleTokenValidator>();

builder.Services.Configure<UniversityEmailOptions>(builder.Configuration.GetSection("UniversityEmail"));

builder.Services.AddFileStorage(builder.Configuration);
builder.Services.AddHostedService<StorageBucketsInitializer>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IStudyPlanProgressReader, StudyPlanProgressReader>();
builder.Services.AddScoped<IStudyPlanLocks, StudyPlanLocks>();
builder.Services.AddScoped<IGroupAccess, GroupAccess>();
builder.Services.AddScoped<IFeatureCounter, ActiveStudyPlansCounter>();

builder.Services.AddScoped<IAuthorizationHandler, AdminAuthorizationHandler>();
builder.Services.AddAuthorization(options => options.AddPolicy(AdminPolicy.Name, policy => policy
    .RequireAuthenticatedUser()
    .AddRequirements(new AdminRequirement())));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = jwtSigningKeys.ValidationKeys,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // WebSockets can't send headers, so SignalR passes the token in the query string.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            },
            OnTokenValidated = async context =>
            {
                var subject = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                    ?? context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                var dbContext = context.HttpContext.RequestServices.GetRequiredService<CampusDbContext>();

                if (!Guid.TryParse(subject, out var userId)
                    || !await dbContext.Users.AnyAsync(x => x.Id == userId, context.HttpContext.RequestAborted))
                {
                    context.Fail("The account is not active.");
                }
            }
        };
    });

builder.Services.AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();
builder.Services.AddEventBus(builder.Configuration, bus =>
{
    bus.AddConsumer<IndexResetConsumer>().Endpoint(endpoint =>
    {
        endpoint.InstanceId = IndexResetConsumer.InstanceId;
        endpoint.Temporary = true;
    });

    bus.AddEntityFrameworkOutbox<CampusDbContext>(outbox =>
    {
        outbox.UsePostgres();
        outbox.UseBusOutbox();
    });
});

builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

builder.Services.AddScoped<IChatNotifier, ChatNotifier>();
builder.Services.AddScoped<IConnectionNotifier, ConnectionNotifier>();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Everything is limited per user, or per IP when the caller isn't signed in.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    // Sign-in and token endpoints are anonymous, so they are limited by IP.
    options.AddPolicy(nameof(RateLimitPolicy.Auth), context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.AddPolicy(nameof(RateLimitPolicy.Scheduling), context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    options.AddPolicy(nameof(RateLimitPolicy.Reporting), context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0
        }));

    // Each add sends an email and each verify tests a code.
    options.AddPolicy(nameof(RateLimitPolicy.UniversityEmail), context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0
        }));
});

var forwardedHeaders = builder.Configuration.GetSection("ForwardedHeaders");

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;

    foreach (var proxy in forwardedHeaders.GetSection("KnownProxies").Get<string[]>() ?? [])
    {
        options.KnownProxies.Add(IPAddress.Parse(proxy));
    }

    foreach (var network in forwardedHeaders.GetSection("KnownNetworks").Get<string[]>() ?? [])
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    }
});

builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(180));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseSecurityHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Campus API v1"));

    app.UseHangfireDashboard("/hangfire");
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).DisableRateLimiting();
app.MapHealthChecks("/health/ready").DisableRateLimiting();
app.MapHub<ChatHub>("/hubs/chat", options => options.CloseOnAuthenticationExpiration = true);

app.Run();

static string PartitionKey(HttpContext context)
{
    var userId = context.User.FindFirstValue("sub") ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);

    return userId is not null
        ? $"user:{userId}"
        : $"ip:{context.Connection.RemoteIpAddress}";
}

public partial class Program;
