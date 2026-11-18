using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusApi.Storage;

public static class FileStorageExtensions
{
    public static IServiceCollection AddFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("FileStorage");
        var options = section.Get<FileStorageOptions>() ?? new FileStorageOptions();

        if (string.IsNullOrWhiteSpace(options.Endpoint)
            || string.IsNullOrWhiteSpace(options.AccessKeyId)
            || string.IsNullOrWhiteSpace(options.SecretAccessKey))
        {
            throw new InvalidOperationException("'FileStorage:Endpoint', 'FileStorage:AccessKeyId' and 'FileStorage:SecretAccessKey' must be configured.");
        }

        services.Configure<FileStorageOptions>(section);
        services.AddSingleton<IFileStorage, S3FileStorage>();

        return services;
    }
}
