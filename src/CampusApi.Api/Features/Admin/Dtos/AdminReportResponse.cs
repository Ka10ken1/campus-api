using CampusApi.Data.Enums.Moderation;


namespace CampusApi.Api.Features.Admin.Dtos;

public record AdminReportResponse
{
    public required Guid Id { get; init; }
    public required AdminUserResponse Reporter { get; init; }
    public required AdminUserResponse ReportedUser { get; init; }
    public required bool ReportedUserSuspended { get; init; }
    public Guid? MessageId { get; init; }
    public string? MessageBody { get; init; }
    public required UserReportReasonEnum Reason { get; init; }
    public string? Details { get; init; }
    public required UserReportStatusEnum Status { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReviewedAt { get; init; }
    public string? ReviewedBy { get; init; }
    public string? ReviewNote { get; init; }
}
