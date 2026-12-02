using CampusApi.Data.Entities.ServiceTiers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.ServiceTiers;

public class ServiceTierGrantEntityConfiguration : IEntityTypeConfiguration<ServiceTierGrant>
{
    public void Configure(EntityTypeBuilder<ServiceTierGrant> builder)
    {
        builder.ToTable("service_tier_grants", "service_tiers",
                x => x.HasCheckConstraint("ck_service_tier_grants_ends_after_starts", "ends_at IS NULL OR ends_at > starts_at"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Note).HasMaxLength(1000);

        builder.HasIndex(x => new { x.UserId, x.StartsAt });

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ServiceTier)
            .WithMany()
            .HasForeignKey(x => x.ServiceTierId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.GrantedByUser)
            .WithMany()
            .HasForeignKey(x => x.GrantedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RevokedByUser)
            .WithMany()
            .HasForeignKey(x => x.RevokedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
