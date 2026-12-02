using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Seeding.ServiceTiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.ServiceTiers;

public class ServiceTierEntityConfiguration : IEntityTypeConfiguration<ServiceTier>
{
    public void Configure(EntityTypeBuilder<ServiceTier> builder)
    {
        builder.ToTable("service_tiers", "service_tiers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();

        builder.SeedServiceTiers();
    }
}
