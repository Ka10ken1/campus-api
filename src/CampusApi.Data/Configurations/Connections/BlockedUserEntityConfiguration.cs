using CampusApi.Data.Entities.Connections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Connections;

public class BlockedUserEntityConfiguration : IEntityTypeConfiguration<BlockedUser>
{
    public void Configure(EntityTypeBuilder<BlockedUser> builder)
    {
        builder.ToTable("blocked_users", x => x.HasCheckConstraint("ck_blocked_users_not_self", "user_id <> blocked_user_id"));

        builder.HasKey(x => new { x.UserId, x.BlockedUserId });

        builder.HasIndex(x => x.BlockedUserId);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Blocked)
            .WithMany()
            .HasForeignKey(x => x.BlockedUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
