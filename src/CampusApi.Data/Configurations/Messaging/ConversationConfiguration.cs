using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Messaging;

public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations", x => x.HasCheckConstraint("ck_conversations_group_has_name", "type <> 'Group' OR name IS NOT NULL"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).HasDefaultValue(ConversationType.Direct);
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.DirectKey).HasMaxLength(73);

        builder.HasIndex(x => x.DirectKey).IsUnique().HasFilter("direct_key IS NOT NULL");

        builder.HasOne(x => x.CreatedBy)
            .WithMany()
            .HasForeignKey(x => x.CreatedById)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
