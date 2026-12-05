using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Files;

namespace CampusApi.Data.Entities.Files;

public class FileObject
{
    public Guid Id { get; set; }

    public Guid CreatedByUserId { get; set; }
    public User? CreatedByUser { get; set; }

    public Guid? BucketId { get; set; }
    public FileBucket? Bucket { get; set; }

    public Guid MediaStoreId { get; set; }

    public required string StorageKey { get; set; }

    public string? OriginalFileName { get; set; }

    public required string ContentType { get; set; }

    public long SizeBytes { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }

    public FileStatusEnum Status { get; set; }

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
