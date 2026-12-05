using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Users;

public class UserStatusEntityConfiguration : IEntityTypeConfiguration<UserStatus>
{
    public void Configure(EntityTypeBuilder<UserStatus> builder)
    {
        builder.ToTable("user_statuses");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Name).HasMaxLength(50).IsRequired();

        builder.HasData(
            new UserStatus { Id = UserStatusEnum.Active, Name = "Active" },
            new UserStatus { Id = UserStatusEnum.Deactivated, Name = "Deactivated" },
            new UserStatus { Id = UserStatusEnum.Suspended, Name = "Suspended" },
            new UserStatus { Id = UserStatusEnum.PendingDeletion, Name = "PendingDeletion" },
            new UserStatus { Id = UserStatusEnum.Erased, Name = "Erased" });
    }
}
