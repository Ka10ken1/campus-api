using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Messaging;

public class ConversationParticipantEntityConfiguration : IEntityTypeConfiguration<ConversationParticipant>
{
    public void Configure(EntityTypeBuilder<ConversationParticipant> builder)
    {
        builder.ToTable("conversation_participants");

        builder.HasKey(x => new { x.ConversationId, x.UserId });

        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).HasDefaultValue(ParticipantRoleEnum.Member);

        builder.HasIndex(x => x.UserId);

        builder.HasOne(x => x.Conversation)
            .WithMany(x => x.Participants)
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.User)
            .WithMany(x => x.ConversationParticipants)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
