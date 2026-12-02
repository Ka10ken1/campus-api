using CampusApi.Data.Entities.ServiceTiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.ServiceTiers;

public class FeatureUsageEntityConfiguration : IEntityTypeConfiguration<FeatureUsage>
{
    public void Configure(EntityTypeBuilder<FeatureUsage> builder)
    {
        builder.ToTable("feature_usages", "service_tiers");

        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.UserId, x.FeatureId, x.OccurredAt });
        builder.HasIndex(x => x.OccurredAt);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Feature)
            .WithMany()
            .HasForeignKey(x => x.FeatureId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
