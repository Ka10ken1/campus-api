using CampusApi.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations;

public class UniversityEmailConfiguration : IEntityTypeConfiguration<UniversityEmail>
{
    public void Configure(EntityTypeBuilder<UniversityEmail> builder)
    {
        builder.ToTable("university_emails");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(320).IsRequired();
        builder.Property(x => x.VerificationTokenHash).HasMaxLength(128);

        // A deleted account's emails can be registered again by a new account.
        builder.HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("deleted_on IS NULL");
        builder.HasIndex(x => x.VerificationTokenHash);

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
