using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums;

namespace CampusApi.Data.Entities.Moderation;

public class UserReport
{
    public Guid Id { get; set; }

    public Guid ReporterId { get; set; }
    public User? Reporter { get; set; }

    public Guid ReportedUserId { get; set; }
    public User? ReportedUser { get; set; }

    public Guid? MessageId { get; set; }
    public Message? Message { get; set; }

    public string? MessageBody { get; set; }

    public UserReportReason Reason { get; set; }
    public string? Details { get; set; }

    public UserReportStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }

    public Guid? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }

    public string? ReviewNote { get; set; }
}
