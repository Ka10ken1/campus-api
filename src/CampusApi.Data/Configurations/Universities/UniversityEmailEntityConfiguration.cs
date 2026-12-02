using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Universities;

public class UniversityEmailEntityConfiguration : IEntityTypeConfiguration<UniversityEmail>
{
    public void Configure(EntityTypeBuilder<UniversityEmail> builder)
    {
        builder.ToTable("university_emails");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(320).IsRequired();
        builder.Property(x => x.VerificationCodeHash).HasMaxLength(128);

        // Only a verified address is exclusive, so a pending claim can't block its real owner.
        builder.HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("verified_at IS NOT NULL AND deleted_on IS NULL");

        builder.HasIndex(x => new { x.UserId, x.NormalizedEmail }).IsUnique().HasFilter("deleted_on IS NULL");

        builder.HasQueryFilter(x => x.DeletedOn == null);

        builder.HasOne(x => x.User)
            .WithMany(x => x.UniversityEmails)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.University)
            .WithMany(x => x.UniversityEmails)
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
