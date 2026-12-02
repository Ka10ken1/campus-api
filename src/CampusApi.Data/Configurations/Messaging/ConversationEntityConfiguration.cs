using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Messaging;

public class ConversationEntityConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations", x => x.HasCheckConstraint("ck_conversations_group_has_name", "type <> 'Group' OR name IS NOT NULL"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).HasDefaultValue(ConversationTypeEnum.Direct);
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.DirectKey).HasMaxLength(73);
        builder.Property(x => x.PhotoUrl).HasMaxLength(2048);

        builder.Property(x => x.MediaStoreId).HasDefaultValueSql("gen_random_uuid()");

        builder.HasIndex(x => x.DirectKey).IsUnique().HasFilter("direct_key IS NOT NULL");
        builder.HasIndex(x => x.MediaStoreId).IsUnique();

        builder.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.PhotoFile)
            .WithMany()
            .HasForeignKey(x => x.PhotoFileId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
