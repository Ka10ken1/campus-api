using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Seeding.ServiceTiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.ServiceTiers;

public class ServiceTierLimitEntityConfiguration : IEntityTypeConfiguration<ServiceTierLimit>
{
    public void Configure(EntityTypeBuilder<ServiceTierLimit> builder)
    {
        builder.ToTable("service_tier_limits", "service_tiers", x => x.HasCheckConstraint("ck_service_tier_limits_limit_not_negative", "\"limit\" IS NULL OR \"limit\" >= 0"));

        builder.HasKey(x => new { x.ServiceTierId, x.FeatureId });

        builder.HasOne(x => x.ServiceTier)
            .WithMany(x => x.Limits)
            .HasForeignKey(x => x.ServiceTierId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Feature)
            .WithMany()
            .HasForeignKey(x => x.FeatureId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.UpdatedByUser)
            .WithMany()
            .HasForeignKey(x => x.UpdatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.SeedServiceTierLimits();
    }
}
