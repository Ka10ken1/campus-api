using CampusApi.Data.Entities.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Notifications;

public class DeviceTokenEntityConfiguration : IEntityTypeConfiguration<DeviceToken>
{
    public void Configure(EntityTypeBuilder<DeviceToken> builder)
    {
        builder.ToTable("device_tokens");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Token).HasMaxLength(512).IsRequired();
        builder.Property(x => x.InstallationId).HasMaxLength(64);
        builder.Property(x => x.Platform).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(x => x.Token).IsUnique();
        builder.HasIndex(x => x.InstallationId).IsUnique().HasFilter("installation_id IS NOT NULL");
        builder.HasIndex(x => x.UserId);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
