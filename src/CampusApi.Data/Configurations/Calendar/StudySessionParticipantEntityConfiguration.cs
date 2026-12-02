using CampusApi.Data.Entities.Calendar;
using CampusApi.Data.Enums.Calendar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Calendar;

public class StudySessionParticipantEntityConfiguration : IEntityTypeConfiguration<StudySessionParticipant>
{
    public void Configure(EntityTypeBuilder<StudySessionParticipant> builder)
    {
        builder.ToTable("study_session_participants");

        builder.HasKey(x => new { x.StudySessionId, x.UserId });

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(RsvpStatusEnum.Going);

        builder.HasIndex(x => x.UserId);

        builder.HasOne(x => x.StudySession)
            .WithMany(x => x.Participants)
            .HasForeignKey(x => x.StudySessionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
