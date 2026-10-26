using CampusApi.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations;

public class UniversityEmailConfiguration : IEntityTypeConfiguration<UniversityEmail>
{
    public void Configure(EntityTypeBuilder<UniversityEmail> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.NormalizedEmail).HasMaxLength(320).IsRequired();
        builder.Property(x => x.VerificationTokenHash).HasMaxLength(128);

        builder.HasIndex(x => x.NormalizedEmail).IsUnique();
        builder.HasIndex(x => x.VerificationTokenHash);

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
