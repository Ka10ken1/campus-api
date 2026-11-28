using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities.Policies;

public class Policy
{
    public Guid Id { get; set; }

    public PolicyType Type { get; set; }
    public int Version { get; set; }

    public required string Content { get; set; }

    public DateTimeOffset PublishedAt { get; set; }
}
