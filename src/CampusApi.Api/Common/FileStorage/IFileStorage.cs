namespace CampusApi.Api.Common.FileStorage;

public interface IFileStorage
{
    string CreateUploadUrl(string bucketKey, string objectKey, string contentType);

    Task<StoredObjectInfo?> GetObjectInfoAsync(string bucketKey, string objectKey, CancellationToken cancellationToken);

    Task CopyObjectAsync(string bucketKey, string sourceKey, string destinationKey, CancellationToken cancellationToken);

    Task<byte[]?> ReadHeadAsync(string bucketKey, string objectKey, int count, CancellationToken cancellationToken);

    string GetPublicUrl(string bucketKey, string objectKey);

    Task DeleteObjectAsync(string bucketKey, string objectKey, CancellationToken cancellationToken);

    Task DeletePrefixAsync(string bucketKey, string prefix, CancellationToken cancellationToken);
}
