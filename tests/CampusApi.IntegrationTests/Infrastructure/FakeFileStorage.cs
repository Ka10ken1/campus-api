using System.Collections.Concurrent;
using CampusApi.Storage;

namespace CampusApi.IntegrationTests.Infrastructure;

/// Storage kept in memory, so tests can upload, check and move files without S3.
public class FakeFileStorage : IFileStorage
{
    private readonly ConcurrentDictionary<(string Bucket, string Key), (byte[] Bytes, string ContentType)> _objects = new();

    public void Put(string bucketKey, string objectKey, byte[] bytes, string contentType) =>
        _objects[(bucketKey, objectKey)] = (bytes, contentType);

    public bool Exists(string bucketKey, string objectKey) => _objects.ContainsKey((bucketKey, objectKey));

    public string CreateUploadUrl(string bucketKey, string objectKey, string contentType, long sizeBytes) =>
        $"https://upload.test/{bucketKey}/{objectKey}";

    public Task<StoredObjectInfo?> GetObjectInfoAsync(string bucketKey, string objectKey, CancellationToken cancellationToken) =>
        Task.FromResult(_objects.TryGetValue((bucketKey, objectKey), out var stored)
            ? new StoredObjectInfo(stored.Bytes.Length, stored.ContentType)
            : null);

    public Task CopyObjectAsync(string sourceBucketKey, string sourceKey, string destinationBucketKey, string destinationKey, CancellationToken cancellationToken)
    {
        _objects[(destinationBucketKey, destinationKey)] = _objects[(sourceBucketKey, sourceKey)];

        return Task.CompletedTask;
    }

    public Task<byte[]?> ReadHeadAsync(string bucketKey, string objectKey, int count, CancellationToken cancellationToken) =>
        Task.FromResult(_objects.TryGetValue((bucketKey, objectKey), out var stored) ? stored.Bytes.Take(count).ToArray() : null);

    public string GetPublicUrl(string bucketKey, string objectKey) => $"https://files.test/{bucketKey}/{objectKey}";

    public string CreateDownloadUrl(string bucketKey, string objectKey, string? fileName) =>
        $"https://download.test/{bucketKey}/{objectKey}";

    public Task DeleteObjectAsync(string bucketKey, string objectKey, CancellationToken cancellationToken)
    {
        _objects.TryRemove((bucketKey, objectKey), out _);

        return Task.CompletedTask;
    }

    public Task<bool> CreateBucketIfMissingAsync(string bucketKey, CancellationToken cancellationToken) => Task.FromResult(false);

    public Task DeletePrefixAsync(string bucketKey, string prefix, CancellationToken cancellationToken)
    {
        foreach (var key in _objects.Keys.Where(x => x.Bucket == bucketKey && x.Key.StartsWith(prefix)))
        {
            _objects.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }
}
