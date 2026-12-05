using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Users;

public class UserEntityConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.DisplayName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(320);
        builder.Property(x => x.AvatarUrl).HasMaxLength(2048);
        builder.Property(x => x.Bio).HasMaxLength(500);
        builder.Property(x => x.Interests).HasDefaultValueSql("'{}'");

        // Database defaults so existing users get the open settings when the columns are added.
        builder.Property(x => x.ProfileVisibility)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(ProfileVisibilityEnum.Everyone);

        builder.Property(x => x.MessagePermission)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(MessagePermissionEnum.Everyone);

        builder.Property(x => x.Role)
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(UserRoleEnum.User);

        builder.Property(x => x.MediaStoreId).HasDefaultValueSql("gen_random_uuid()");

        builder.HasIndex(x => x.MediaStoreId).IsUnique();

        builder.Property(x => x.StatusId).HasDefaultValue(UserStatusEnum.Active);

        builder.HasIndex(x => x.StatusId);

        builder.HasOne(x => x.Status)
            .WithMany()
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.DisplayName).HasMethod("gin").HasOperators("gin_trgm_ops");

        builder.HasOne(x => x.AvatarFile)
            .WithMany()
            .HasForeignKey(x => x.AvatarFileId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasQueryFilter(x => x.StatusId == UserStatusEnum.Active);
    }
}
