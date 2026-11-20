using CampusApi.Data.Enums;

namespace CampusApi.Api.Common.ServiceTiers;

public interface IFeatureCounter
{
    FeatureEnum Feature { get; }

    Task<long> CountAsync(Guid userId, CancellationToken cancellationToken);
}
