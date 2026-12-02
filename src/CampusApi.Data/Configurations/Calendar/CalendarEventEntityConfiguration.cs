using CampusApi.Data.Entities.Calendar;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Calendar;

public class CalendarEventEntityConfiguration : IEntityTypeConfiguration<CalendarEvent>
{
    public void Configure(EntityTypeBuilder<CalendarEvent> builder)
    {
        builder.ToTable("calendar_events", x => x.HasCheckConstraint("ck_calendar_events_ends_after_starts", "ends_at > starts_at"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.Location).HasMaxLength(500);

        builder.HasIndex(x => new { x.OwnerUserId, x.StartsAt });

        builder.HasIndex(x => new { x.OwnerUserId, x.StudySessionId })
            .IsUnique()
            .HasFilter("study_session_id IS NOT NULL");

        builder.HasIndex(x => x.StudySessionId);

        builder.HasIndex(x => x.RemindAt)
            .HasFilter("remind_at IS NOT NULL AND reminder_sent_at IS NULL");

        builder.HasOne(x => x.OwnerUser)
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.StudySession)
            .WithMany(x => x.CalendarEvents)
            .HasForeignKey(x => x.StudySessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
