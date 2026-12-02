using CampusApi.Data.Entities.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Users;

public class SkillEntityConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable("skills");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).HasMaxLength(40).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(40).IsRequired();

        builder.HasIndex(x => x.NormalizedName).IsUnique();
    }
}
