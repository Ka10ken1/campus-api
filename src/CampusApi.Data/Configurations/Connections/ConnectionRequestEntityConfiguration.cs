using CampusApi.Data.Entities.Connections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Connections;

public class ConnectionRequestEntityConfiguration : IEntityTypeConfiguration<ConnectionRequest>
{
    public void Configure(EntityTypeBuilder<ConnectionRequest> builder)
    {
        builder.ToTable("connection_requests", x => x.HasCheckConstraint("ck_connection_requests_not_self", "requester_user_id <> receiver_user_id"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property<string>("PairKey")
            .HasComputedColumnSql("least(requester_user_id, receiver_user_id)::text || ':' || greatest(requester_user_id, receiver_user_id)::text", stored: true);

        builder.HasIndex("PairKey").IsUnique().HasDatabaseName("ux_connection_requests_pair");
        builder.HasIndex(x => new { x.RequesterUserId, x.ReceiverUserId }).IsUnique();
        builder.HasIndex(x => new { x.ReceiverUserId, x.Status });
        builder.HasIndex(x => new { x.RequesterUserId, x.Status });

        builder.HasOne(x => x.RequesterUser)
            .WithMany()
            .HasForeignKey(x => x.RequesterUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ReceiverUser)
            .WithMany()
            .HasForeignKey(x => x.ReceiverUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
