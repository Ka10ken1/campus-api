namespace CampusApi.Api.Common.ServiceTiers;

public record QuotaUsage(long Used, DateTimeOffset? ResetsAt);
