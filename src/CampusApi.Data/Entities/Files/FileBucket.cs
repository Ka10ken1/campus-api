namespace CampusApi.Data.Entities.Files;

public class FileBucket
{
    public Guid Id { get; set; }
    public required string Key { get; set; }
    public long MaxSizeBytes { get; set; }
    public List<string> AllowedContentTypes { get; set; } = [];
    public bool IsPublic { get; set; }

    public ICollection<FileObject> Files { get; set; } = [];
}
