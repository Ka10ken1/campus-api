using CampusApi.Data.Entities.Files;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Files;

public class FileObjectConfiguration : IEntityTypeConfiguration<FileObject>
{
    public void Configure(EntityTypeBuilder<FileObject> builder)
    {
        builder.ToTable("file_objects", "file_storage");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.StorageKey).HasMaxLength(300).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255);
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(FileStatus.Pending);

        builder.HasIndex(x => new { x.BucketId, x.StorageKey }).IsUnique();
        builder.HasIndex(x => x.MediaStoreId);
        builder.HasIndex(x => x.CreatedByUserId);
        builder.HasIndex(x => new { x.Status, x.CreatedOn });

        builder.HasOne(x => x.CreatedBy)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Bucket)
            .WithMany(x => x.Files)
            .HasForeignKey(x => x.BucketId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
