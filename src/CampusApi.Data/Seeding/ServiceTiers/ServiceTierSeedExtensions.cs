using CampusApi.Data.Entities.ServiceTiers;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Data.Seeding.ServiceTiers;

public static class ServiceTierSeedExtensions
{
    private const long Megabyte = 1024 * 1024;

    public static EntityTypeBuilder<ServiceTier> SeedServiceTiers(this EntityTypeBuilder<ServiceTier> builder)
    {
        builder.HasData(
            new ServiceTier { Id = ServiceTierEnum.Free, Name = "Free" },
            new ServiceTier { Id = ServiceTierEnum.Pro, Name = "Pro" }
        );

        return builder;
    }

    public static EntityTypeBuilder<ServiceTierLimit> SeedServiceTierLimits(this EntityTypeBuilder<ServiceTierLimit> builder)
    {
        builder.HasData(
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Free, FeatureId = FeatureEnum.CrossUniversityDiscovery, IsEnabled = false },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Free, FeatureId = FeatureEnum.DailyConnectionRequests, IsEnabled = true, Limit = 10 },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Free, FeatureId = FeatureEnum.UploadMaxSize, IsEnabled = true, Limit = 10 * Megabyte },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Free, FeatureId = FeatureEnum.ActiveStudyPlans, IsEnabled = true, Limit = 1 },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Free, FeatureId = FeatureEnum.MonthlyAiHelperRequests, IsEnabled = true, Limit = 10 },

            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Pro, FeatureId = FeatureEnum.CrossUniversityDiscovery, IsEnabled = true },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Pro, FeatureId = FeatureEnum.DailyConnectionRequests, IsEnabled = true, Limit = 50 },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Pro, FeatureId = FeatureEnum.UploadMaxSize, IsEnabled = true, Limit = 50 * Megabyte },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Pro, FeatureId = FeatureEnum.ActiveStudyPlans, IsEnabled = true, Limit = null },
            new ServiceTierLimit { ServiceTierId = ServiceTierEnum.Pro, FeatureId = FeatureEnum.MonthlyAiHelperRequests, IsEnabled = true, Limit = 200 });

        return builder;
    }
}
