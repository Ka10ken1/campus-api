using CampusApi.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CampusApi.UnitTests.Files;

public class S3FileStorageTests
{
    [Fact]
    public void The_upload_url_is_signed_for_the_declared_size_and_type()
    {
        using var storage = new S3FileStorage(
            Options.Create(new FileStorageOptions
            {
                Endpoint = "https://storage.test",
                AccessKeyId = "key",
                SecretAccessKey = "secret",
                BucketPrefix = "campus-"
            }),
            NullLogger<S3FileStorage>.Instance);

        var url = new Uri(storage.CreateUploadUrl(FileBucketKeys.Staging, "store/file.png", "image/png", 1234));

        var signedHeaders = System.Web.HttpUtility.ParseQueryString(url.Query)["X-Amz-SignedHeaders"]!.Split(';');

        Assert.Contains("content-length", signedHeaders);
        Assert.Contains("content-type", signedHeaders);
    }
}
