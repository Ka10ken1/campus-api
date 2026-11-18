using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusApi.Messaging;

public static class MessagingExtensions
{
    public static IServiceCollection AddEventBus(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? configure = null)
    {
        var options = configuration.GetSection("RabbitMq").Get<RabbitMqOptions>() ?? new RabbitMqOptions();

        return services.AddMassTransit(bus =>
        {
            bus.SetKebabCaseEndpointNameFormatter();
            configure?.Invoke(bus);

            if (!options.IsConfigured)
            {
                bus.UsingInMemory((context, inMemory) => inMemory.ConfigureEndpoints(context));

                return;
            }

            bus.AddPublishMessageScheduler();

            bus.UsingRabbitMq((context, rabbitMq) =>
            {
                rabbitMq.Host(options.Host, options.Port, options.VirtualHost, host =>
                {
                    host.Username(options.UserName);
                    host.Password(options.Password);
                });

                rabbitMq.UsePublishMessageScheduler();
                rabbitMq.UseDelayedRedelivery(redelivery => redelivery.Intervals(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)));
                rabbitMq.UseMessageRetry(retry => retry.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(2)));
                rabbitMq.ConfigureEndpoints(context);
            });
        });
    }
}
