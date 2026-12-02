using CampusApi.Data.Enums.ServiceTiers;


namespace CampusApi.Api.Features.ServiceTiers.Limits;

public interface IFeatureCounter
{
    FeatureEnum Feature { get; }

    Task<long> CountAsync(Guid userId, CancellationToken cancellationToken);
}
