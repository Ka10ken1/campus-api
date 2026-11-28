using CampusApi.Api.Features.Auth.External;
using CampusApi.Storage;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusApi.IntegrationTests.Infrastructure;

public class ApiFactory : WebApplicationFactory<Program>
{
    public FakeFileStorage Storage { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.Configure<MassTransitHostOptions>(options =>
            {
                options.WaitUntilStarted = false;
                options.StopTimeout = TimeSpan.FromSeconds(1);
            });

            services.RemoveAll<IFileStorage>();
            services.AddSingleton<IFileStorage>(Storage);

            services.AddSingleton<IStartupFilter, TestClientAddressStartupFilter>();

            services.RemoveAll<IExternalTokenValidator>();
            services.AddScoped<IExternalTokenValidator, FakeExternalTokenValidator>();
        });
    }
}
