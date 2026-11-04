using System.Text;
using System.Text.Json.Serialization;
using CampusApi.Api.Common.Email;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.FileStorage;
using CampusApi.Api.Common.OpenApi;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Auth.External;
using CampusApi.Api.Features.Auth.Tokens;
using CampusApi.Api.Features.ConnectionRequests.Realtime;
using CampusApi.Api.Features.Conversations;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Api.Features.UniversityEmails;
using CampusApi.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

builder.Services.AddDbContext<CampusDbContext>(options =>
    options
        .UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite())
        .UseSnakeCaseNamingConvention());

var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtOptions = jwtSection.Get<JwtOptions>()
    ?? throw new InvalidOperationException("Configuration section 'Jwt' is missing.");

if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey))
{
    throw new InvalidOperationException("'Jwt:SigningKey' is not configured.");
}

builder.Services.Configure<JwtOptions>(jwtSection);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IMessagingPolicy, MessagingPolicy>();

builder.Services.AddMediatR(config => config.RegisterServicesFromAssembly(typeof(Program).Assembly));

builder.Services.Configure<GoogleOptions>(builder.Configuration.GetSection("Google"));

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<GoogleTokenValidator>();
    builder.Services.AddScoped<IExternalTokenValidator, DevTokenValidator>();
}
else
{
    builder.Services.AddScoped<IExternalTokenValidator, GoogleTokenValidator>();
}

builder.Services.Configure<UniversityEmailOptions>(builder.Configuration.GetSection("UniversityEmail"));

var emailSection = builder.Configuration.GetSection("Email");
var emailOptions = emailSection.Get<EmailOptions>() ?? new EmailOptions();

if (string.IsNullOrWhiteSpace(emailOptions.Host))
{
    throw new InvalidOperationException("'Email:Host' is not configured.");
}

if (string.IsNullOrWhiteSpace(emailOptions.FromAddress))
{
    throw new InvalidOperationException("'Email:FromAddress' is not configured.");
}

builder.Services.Configure<EmailOptions>(emailSection);
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();

var fileStorageSection = builder.Configuration.GetSection("FileStorage");
var fileStorageOptions = fileStorageSection.Get<FileStorageOptions>() ?? new FileStorageOptions();

if (string.IsNullOrWhiteSpace(fileStorageOptions.Endpoint)
    || string.IsNullOrWhiteSpace(fileStorageOptions.AccessKeyId)
    || string.IsNullOrWhiteSpace(fileStorageOptions.SecretAccessKey))
{
    throw new InvalidOperationException("'FileStorage:Endpoint', 'FileStorage:AccessKeyId' and 'FileStorage:SecretAccessKey' must be configured.");
}

builder.Services.Configure<FileStorageOptions>(fileStorageSection);
builder.Services.AddSingleton<IFileStorage, S3FileStorage>();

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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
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
            }
        };
    });

builder.Services.AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();
builder.Services.AddScoped<IChatNotifier, ChatNotifier>();
builder.Services.AddScoped<IConnectionNotifier, ConnectionNotifier>();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Campus API v1"));
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

app.Run();
