using CampusApi.Data.Enums;

namespace CampusApi.Api.Common.Exceptions;

public class ServiceTierLimitException(FeatureEnum feature, long? limit, DateTimeOffset? resetsAt, string message)
    : CampusException(ErrorCode.ServiceTierLimitReached, message)
{
    public FeatureEnum Feature { get; } = feature;
    public long? Limit { get; } = limit;
    public DateTimeOffset? ResetsAt { get; } = resetsAt;
}
