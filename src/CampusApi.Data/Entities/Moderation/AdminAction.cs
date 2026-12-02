using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Moderation;

namespace CampusApi.Data.Entities.Moderation;

public class AdminAction
{
    public Guid Id { get; set; }

    public Guid AdminUserId { get; set; }
    public User? AdminUser { get; set; }

    public AdminActionTypeEnum Type { get; set; }

    public Guid? TargetUserId { get; set; }
    public User? TargetUser { get; set; }

    public Guid? ReportId { get; set; }
    public UserReport? Report { get; set; }

    public string? Note { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
