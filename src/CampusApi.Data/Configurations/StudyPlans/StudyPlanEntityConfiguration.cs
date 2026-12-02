using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanEntityConfiguration : IEntityTypeConfiguration<StudyPlan>
{
    public void Configure(EntityTypeBuilder<StudyPlan> builder)
    {
        builder.ToTable("study_plans", "study_plans", x =>
        {
            x.HasCheckConstraint("ck_study_plans_exam_has_date", "kind <> 1 OR exam_date IS NOT NULL");
            x.HasCheckConstraint("ck_study_plans_study_weekdays", "study_weekdays BETWEEN 1 AND 127");
            x.HasCheckConstraint("ck_study_plans_minutes_per_day", "minutes_per_day BETWEEN 5 AND 1440");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);
        builder.Property(x => x.TimeZoneId).HasMaxLength(100).IsRequired();

        builder.HasIndex(x => x.MediaStoreId).IsUnique();
        builder.HasIndex(x => new { x.OwnerUserId, x.CreatedAt });

        builder.HasIndex(x => x.OwnerUserId)
            .HasFilter("completed_at IS NULL AND archived_at IS NULL");

        builder.HasIndex(x => x.NextReminderAt)
            .HasFilter("next_reminder_at IS NOT NULL");

        builder.HasOne(x => x.OwnerUser)
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
