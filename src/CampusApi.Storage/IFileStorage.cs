namespace CampusApi.Storage;

public interface IFileStorage
{
    string CreateUploadUrl(string bucketKey, string objectKey, string contentType, long sizeBytes);

    Task<StoredObjectInfo?> GetObjectInfoAsync(string bucketKey, string objectKey, CancellationToken cancellationToken);

    Task CopyObjectAsync(string sourceBucketKey, string sourceKey, string destinationBucketKey, string destinationKey, CancellationToken cancellationToken);

    Task<byte[]?> ReadHeadAsync(string bucketKey, string objectKey, int count, CancellationToken cancellationToken);

    string GetPublicUrl(string bucketKey, string objectKey);

    string CreateDownloadUrl(string bucketKey, string objectKey, string? fileName);

    Task DeleteObjectAsync(string bucketKey, string objectKey, CancellationToken cancellationToken);

    Task<bool> CreateBucketIfMissingAsync(string bucketKey, CancellationToken cancellationToken);

    Task DeletePrefixAsync(string bucketKey, string prefix, CancellationToken cancellationToken);
}
