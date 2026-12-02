using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Seeding.Universities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Universities;

public class UniversityDomainEntityConfiguration : IEntityTypeConfiguration<UniversityDomain>
{
    public void Configure(EntityTypeBuilder<UniversityDomain> builder)
    {
        builder.ToTable("university_domains");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Domain).HasMaxLength(255).IsRequired();

        builder.HasIndex(x => x.Domain).IsUnique();

        builder.HasOne(x => x.University)
            .WithMany(x => x.Domains)
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.SeedUniversityDomains();
    }
}
