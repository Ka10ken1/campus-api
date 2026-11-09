using CampusApi.Data.Entities.Connections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Connections;

public class ConnectionRequestConfiguration : IEntityTypeConfiguration<ConnectionRequest>
{
    public void Configure(EntityTypeBuilder<ConnectionRequest> builder)
    {
        builder.ToTable("connection_requests", x => x.HasCheckConstraint("ck_connection_requests_not_self", "requester_id <> receiver_id"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);

        builder.Property<string>("PairKey")
            .HasComputedColumnSql("least(requester_id, receiver_id)::text || ':' || greatest(requester_id, receiver_id)::text", stored: true);

        builder.HasIndex("PairKey").IsUnique().HasDatabaseName("ux_connection_requests_pair");
        builder.HasIndex(x => new { x.RequesterId, x.ReceiverId }).IsUnique();
        builder.HasIndex(x => new { x.ReceiverId, x.Status });
        builder.HasIndex(x => new { x.RequesterId, x.Status });

        builder.HasOne(x => x.Requester)
            .WithMany()
            .HasForeignKey(x => x.RequesterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Receiver)
            .WithMany()
            .HasForeignKey(x => x.ReceiverId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
