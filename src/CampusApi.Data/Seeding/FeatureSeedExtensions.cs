using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Seeding;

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
                Kind = FeatureKind.Toggle,
                Period = FeaturePeriod.None
            },
            new Feature
            {
                Id = FeatureEnum.DailyConnectionRequests,
                Name = "Connection requests",
                Description = "Connection requests you can send in 24 hours.",
                Kind = FeatureKind.Quota,
                Period = FeaturePeriod.Rolling24Hours
            },
            new Feature
            {
                Id = FeatureEnum.ChatAttachmentMaxSize,
                Name = "Chat attachment size",
                Description = "Largest file you can send in a chat, in bytes.",
                Kind = FeatureKind.MaxSize,
                Period = FeaturePeriod.None
            },
            new Feature
            {
                Id = FeatureEnum.ActiveStudyPlans,
                Name = "Active study plans",
                Description = "Study plans you can have active at the same time.",
                Kind = FeatureKind.MaxCount,
                Period = FeaturePeriod.None
            },
            new Feature
            {
                Id = FeatureEnum.MonthlyAiHelperRequests,
                Name = "AI helper requests",
                Description = "AI helper requests per calendar month.",
                Kind = FeatureKind.Quota,
                Period = FeaturePeriod.CalendarMonth
            });

        return builder;
    }
}
