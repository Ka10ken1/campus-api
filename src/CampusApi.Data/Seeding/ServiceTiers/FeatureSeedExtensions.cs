using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Enums.ServiceTiers;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Seeding.ServiceTiers;

public static class FeatureSeedExtensions
{
    public static EntityTypeBuilder<Feature> SeedFeatures(this EntityTypeBuilder<Feature> builder)
    {
        builder.HasData(
            new Feature
            {
                Id = FeatureEnum.CrossUniversityDiscovery,
                Name = "Cross-university discovery",
                Description = "Find students at universities other than your own and those nearby.",
                Kind = FeatureKindEnum.Toggle,
                Period = FeaturePeriodEnum.None
            },
            new Feature
            {
                Id = FeatureEnum.DailyConnectionRequests,
                Name = "Connection requests",
                Description = "Connection requests you can send in 24 hours.",
                Kind = FeatureKindEnum.Quota,
                Period = FeaturePeriodEnum.Rolling24Hours
            },
            new Feature
            {
                Id = FeatureEnum.UploadMaxSize,
                Name = "Upload size",
                Description = "Largest file you can upload, in bytes.",
                Kind = FeatureKindEnum.MaxSize,
                Period = FeaturePeriodEnum.None
            },
            new Feature
            {
                Id = FeatureEnum.ActiveStudyPlans,
                Name = "Active study plans",
                Description = "Study plans you can have active at the same time.",
                Kind = FeatureKindEnum.MaxCount,
                Period = FeaturePeriodEnum.None
            },
            new Feature
            {
                Id = FeatureEnum.MonthlyAiHelperRequests,
                Name = "AI helper requests",
                Description = "AI helper requests per calendar month.",
                Kind = FeatureKindEnum.Quota,
                Period = FeaturePeriodEnum.CalendarMonth
            });

        return builder;
    }
}
