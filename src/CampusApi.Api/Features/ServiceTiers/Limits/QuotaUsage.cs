namespace CampusApi.Api.Features.ServiceTiers.Limits;

public record QuotaUsage(long Used, DateTimeOffset? ResetsAt);
