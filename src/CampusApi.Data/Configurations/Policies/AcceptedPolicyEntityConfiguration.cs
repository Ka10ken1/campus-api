using CampusApi.Data.Entities.Policies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Policies;

public class AcceptedPolicyEntityConfiguration : IEntityTypeConfiguration<AcceptedPolicy>
{
    public void Configure(EntityTypeBuilder<AcceptedPolicy> builder)
    {
        builder.ToTable("accepted_policies");

        builder.HasKey(x => new { x.UserId, x.PolicyId });

        builder.HasIndex(x => x.PolicyId);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Policy)
            .WithMany()
            .HasForeignKey(x => x.PolicyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
