namespace CampusApi.Worker.Email;

public static class EmailExtensions
{
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("Email");
        var options = section.Get<EmailOptions>() ?? new EmailOptions();

        if (string.IsNullOrWhiteSpace(options.Host))
        {
            throw new InvalidOperationException("'Email:Host' is not configured.");
        }

        if (string.IsNullOrWhiteSpace(options.FromAddress))
        {
            throw new InvalidOperationException("'Email:FromAddress' is not configured.");
        }

        services.Configure<EmailOptions>(section);

        return services.AddSingleton<IEmailSender, SmtpEmailSender>();
    }
}
