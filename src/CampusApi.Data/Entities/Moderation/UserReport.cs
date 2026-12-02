using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Moderation;

namespace CampusApi.Data.Entities.Moderation;

public class UserReport
{
    public Guid Id { get; set; }

    public Guid ReporterUserId { get; set; }
    public User? ReporterUser { get; set; }

    public Guid ReportedUserId { get; set; }
    public User? ReportedUser { get; set; }

    public Guid? MessageId { get; set; }
    public Message? Message { get; set; }

    public string? MessageBody { get; set; }

    public UserReportReasonEnum Reason { get; set; }
    public string? Details { get; set; }

    public UserReportStatusEnum Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }

    public Guid? ReviewedByUserId { get; set; }
    public User? ReviewedByUser { get; set; }

    public string? ReviewNote { get; set; }
}
