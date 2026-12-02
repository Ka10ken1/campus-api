using CampusApi.Api.Features.ServiceTiers.Limits;

namespace CampusApi.Api.Common.Indexes;

public class IndexProvider(ServiceTierIndex serviceTiers)
{
    public ServiceTierIndex ServiceTiers { get; } = serviceTiers;

    public IReadOnlyList<IIndex> All => [ServiceTiers];

    public IIndex Get(string name)
    {
        return All.SingleOrDefault(x => x.Name == name)
            ?? throw new KeyNotFoundException($"There is no index named '{name}'.");
    }
}
