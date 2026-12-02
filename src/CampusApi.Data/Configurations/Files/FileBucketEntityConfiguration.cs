using CampusApi.Data.Entities.Files;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Files;

public class FileBucketEntityConfiguration : IEntityTypeConfiguration<FileBucket>
{
    public void Configure(EntityTypeBuilder<FileBucket> builder)
    {
        builder.ToTable("buckets", "file_storage");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Key).HasMaxLength(100).IsRequired();
        builder.Property(x => x.AllowedContentTypes).HasColumnType("text[]");

        builder.HasIndex(x => x.Key).IsUnique();
    }
}
