using CampusApi.Data.Entities.Policies;
using CampusApi.Data.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Policies;

public class PolicyEntityConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        builder.ToTable("policies", x => x.HasCheckConstraint("ck_policies_version_positive", "version > 0"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Content).IsRequired();

        builder.HasIndex(x => new { x.Type, x.Version }).IsUnique();

        builder.SeedPolicies();
    }
}
