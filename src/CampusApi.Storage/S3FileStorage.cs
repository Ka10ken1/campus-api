using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CampusApi.Storage;

public sealed class S3FileStorage : IFileStorage, IDisposable
{
    private const int DeleteBatchSize = 1000;

    private readonly FileStorageOptions _options;
    private readonly AmazonS3Client _client;
    private readonly ILogger<S3FileStorage> _logger;

    public S3FileStorage(IOptions<FileStorageOptions> options, ILogger<S3FileStorage> logger)
    {
        _options = options.Value;
        _logger = logger;

        var config = new AmazonS3Config
        {
            ServiceURL = _options.Endpoint,
            ForcePathStyle = true,
            AuthenticationRegion = "auto",
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };

        _client = new AmazonS3Client(new BasicAWSCredentials(_options.AccessKeyId, _options.SecretAccessKey), config);
    }

    public string CreateUploadUrl(string bucketKey, string objectKey, string contentType, long sizeBytes)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = BucketName(bucketKey),
            Key = objectKey,
            Verb = HttpVerb.PUT,
            ContentType = contentType,
            Expires = DateTime.UtcNow.AddMinutes(_options.UploadUrlLifetimeMinutes)
        };

        request.Headers.ContentLength = sizeBytes;

        return _client.GetPreSignedURL(request);
    }

    public async Task<StoredObjectInfo?> GetObjectInfoAsync(string bucketKey, string objectKey, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _client.GetObjectMetadataAsync(BucketName(bucketKey), objectKey, cancellationToken);

            return new StoredObjectInfo(response.ContentLength, response.Headers.ContentType);
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (AmazonS3Exception e)
        {
            LogFailure(e, "HEAD", bucketKey, objectKey);

            throw;
        }
    }

    public async Task CopyObjectAsync(string sourceBucketKey, string sourceKey, string destinationBucketKey, string destinationKey, CancellationToken cancellationToken)
    {
        try
        {
            await _client.CopyObjectAsync(new CopyObjectRequest
            {
                SourceBucket = BucketName(sourceBucketKey),
                SourceKey = sourceKey,
                DestinationBucket = BucketName(destinationBucketKey),
                DestinationKey = destinationKey
            }, cancellationToken);
        }
        catch (AmazonS3Exception e)
        {
            LogFailure(e, $"COPY to {BucketName(destinationBucketKey)}/{destinationKey} from", sourceBucketKey, sourceKey);

            throw;
        }
    }

    public async Task<byte[]?> ReadHeadAsync(string bucketKey, string objectKey, int count, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _client.GetObjectAsync(new GetObjectRequest
            {
                BucketName = BucketName(bucketKey),
                Key = objectKey,
                ByteRange = new ByteRange(0, count - 1)
            }, cancellationToken);

            using var buffer = new MemoryStream();
            await response.ResponseStream.CopyToAsync(buffer, cancellationToken);

            return buffer.ToArray();
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (AmazonS3Exception e)
        {
            LogFailure(e, "GET", bucketKey, objectKey);

            throw;
        }
    }

    public string GetPublicUrl(string bucketKey, string objectKey)
    {
        return _options.PublicUrlTemplate
            .Replace("{bucket}", bucketKey)
            .Replace("{key}", objectKey);
    }

    public string CreateDownloadUrl(string bucketKey, string objectKey, string? fileName)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = BucketName(bucketKey),
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(_options.DownloadUrlLifetimeMinutes)
        };

        if (!string.IsNullOrEmpty(fileName))
        {
            var asciiName = new string(fileName.Select(c => c is >= ' ' and < '\u007f' and not '"' and not '\\' ? c : '_').ToArray());

            request.ResponseHeaderOverrides.ContentDisposition = $"inline; filename=\"{asciiName}\"; filename*=UTF-8''{Uri.EscapeDataString(fileName)}";
        }

        return _client.GetPreSignedURL(request);
    }

    public async Task DeleteObjectAsync(string bucketKey, string objectKey, CancellationToken cancellationToken)
    {
        try
        {
            await _client.DeleteObjectAsync(BucketName(bucketKey), objectKey, cancellationToken);
        }
        catch (AmazonS3Exception e)
        {
            LogFailure(e, "DELETE", bucketKey, objectKey);

            throw;
        }
    }

    public async Task DeletePrefixAsync(string bucketKey, string prefix, CancellationToken cancellationToken)
    {
        var bucketName = BucketName(bucketKey);
        var request = new ListObjectsV2Request { BucketName = bucketName, Prefix = prefix };

        try
        {
            ListObjectsV2Response page;

            do
            {
                page = await _client.ListObjectsV2Async(request, cancellationToken);

                foreach (var batch in (page.S3Objects ?? []).Chunk(DeleteBatchSize))
                {
                    await _client.DeleteObjectsAsync(new DeleteObjectsRequest
                    {
                        BucketName = bucketName,
                        Objects = batch.Select(x => new KeyVersion { Key = x.Key }).ToList()
                    }, cancellationToken);
                }

                request.ContinuationToken = page.NextContinuationToken;
            }
            while (page.IsTruncated == true);
        }
        catch (AmazonS3Exception e)
        {
            LogFailure(e, "DELETE prefix", bucketKey, prefix);

            throw;
        }
    }

    public async Task<bool> CreateBucketIfMissingAsync(string bucketKey, CancellationToken cancellationToken)
    {
        var bucketName = BucketName(bucketKey);

        try
        {
            await _client.HeadBucketAsync(new HeadBucketRequest { BucketName = bucketName }, cancellationToken);

            return false;
        }
        catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
        {
        }

        try
        {
            await _client.PutBucketAsync(new PutBucketRequest { BucketName = bucketName }, cancellationToken);

            return true;
        }
        catch (AmazonS3Exception e) when (e.ErrorCode == "BucketAlreadyOwnedByYou")
        {
            return false;
        }
        catch (AmazonS3Exception e)
        {
            LogFailure(e, "CREATE bucket", bucketKey, string.Empty);

            throw;
        }
    }

    public void Dispose() => _client.Dispose();

    private void LogFailure(AmazonS3Exception e, string operation, string bucketKey, string key)
    {
        _logger.LogError(
            e,
            "Storage {Operation} failed for bucket {Bucket}, key {Key}: HTTP {StatusCode}, code {ErrorCode}, message {Message}",
            operation,
            BucketName(bucketKey),
            key,
            (int)e.StatusCode,
            e.ErrorCode,
            e.Message);
    }

    private string BucketName(string bucketKey) => $"{_options.BucketPrefix}{bucketKey}";
}
