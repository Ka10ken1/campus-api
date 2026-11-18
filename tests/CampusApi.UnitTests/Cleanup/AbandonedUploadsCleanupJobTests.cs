using CampusApi.Data;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums;
using CampusApi.Storage;
using CampusApi.UnitTests.Helpers;
using CampusApi.Worker.Cleanup;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace CampusApi.UnitTests.Cleanup;

public class AbandonedUploadsCleanupJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 18, 3, 30, 0, TimeSpan.Zero);

    private readonly CampusDbContext _dbContext = TestDb.Create();
    private readonly IFileStorage _fileStorage = Substitute.For<IFileStorage>();
    private readonly FileBucket _chatFiles = new() { Id = Guid.NewGuid(), Key = FileBucketKeys.ChatFiles };

    public AbandonedUploadsCleanupJobTests()
    {
        _dbContext.FileBuckets.Add(_chatFiles);
        _dbContext.SaveChanges();
    }

    private AbandonedUploadsCleanupJob Job => new(_dbContext, _fileStorage, new FixedTimeProvider(Now), NullLogger<AbandonedUploadsCleanupJob>.Instance);

    private FileObject AddFile(DateTimeOffset createdOn, FileStatus status = FileStatus.Pending, bool used = false)
    {
        var id = Guid.NewGuid();
        var file = new FileObject
        {
            Id = id,
            CreatedByUserId = Guid.NewGuid(),
            BucketId = used ? _chatFiles.Id : null,
            MediaStoreId = Guid.NewGuid(),
            StorageKey = $"store/{id}.jpg",
            ContentType = "image/jpeg",
            SizeBytes = 100,
            Status = status,
            CreatedOn = createdOn,
            CompletedAt = status == FileStatus.Ready ? createdOn.AddMinutes(1) : null
        };

        _dbContext.FileObjects.Add(file);
        _dbContext.SaveChanges();

        return file;
    }

    [Theory]
    [InlineData(FileStatus.Pending)]
    [InlineData(FileStatus.Ready)]
    public async Task Deletes_uploads_left_in_staging_for_over_a_day(FileStatus status)
    {
        var file = AddFile(Now.AddDays(-2), status);

        await Job.RunAsync(CancellationToken.None);

        await _fileStorage.Received(1).DeleteObjectAsync(FileBucketKeys.Staging, file.StorageKey, Arg.Any<CancellationToken>());
        Assert.Equal(FileStatus.Deleted, file.Status);
        Assert.Equal(Now, file.DeletedOn);
    }

    [Fact]
    public async Task Leaves_recent_uploads_alone()
    {
        var file = AddFile(Now.AddHours(-2), FileStatus.Ready);

        await Job.RunAsync(CancellationToken.None);

        await _fileStorage.DidNotReceiveWithAnyArgs().DeleteObjectAsync(default!, default!, default);
        Assert.Equal(FileStatus.Ready, file.Status);
    }

    [Fact]
    public async Task Leaves_files_that_were_used_alone()
    {
        var file = AddFile(Now.AddDays(-30), FileStatus.Ready, used: true);

        await Job.RunAsync(CancellationToken.None);

        await _fileStorage.DidNotReceiveWithAnyArgs().DeleteObjectAsync(default!, default!, default);
        Assert.Equal(FileStatus.Ready, file.Status);
    }

    [Fact]
    public async Task Keeps_an_upload_when_the_object_cannot_be_deleted()
    {
        var failing = AddFile(Now.AddDays(-3));
        var other = AddFile(Now.AddDays(-2));
        _fileStorage.DeleteObjectAsync(FileBucketKeys.Staging, failing.StorageKey, Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("storage down"));

        await Job.RunAsync(CancellationToken.None);

        Assert.Equal(FileStatus.Pending, failing.Status);
        Assert.Null(failing.DeletedOn);
        Assert.Equal(FileStatus.Deleted, other.Status);
    }
}
