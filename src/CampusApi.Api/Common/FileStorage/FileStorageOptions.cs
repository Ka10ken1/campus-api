namespace CampusApi.Api.Common.FileStorage;

public class FileStorageOptions
{
    public string Endpoint { get; set; } = string.Empty;
    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    public string BucketPrefix { get; set; } = string.Empty;
    public string PublicUrlTemplate { get; set; } = string.Empty;
    public int UploadUrlLifetimeMinutes { get; set; } = 10;
}
