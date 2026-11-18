namespace CampusApi.Storage;

public class FileStorageOptions
{
    public string Endpoint { get; set; } = string.Empty;
    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    public string BucketPrefix { get; set; } = string.Empty;
    public string PublicUrlTemplate { get; set; } = string.Empty;
    public int UploadUrlLifetimeMinutes { get; set; } = 10;
    public int DownloadUrlLifetimeMinutes { get; set; } = 60;
    public bool CreateBucketsOnStartup { get; set; } = true;
}
