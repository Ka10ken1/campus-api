using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanEntryEntityConfiguration : IEntityTypeConfiguration<StudyPlanEntry>
{
    public void Configure(EntityTypeBuilder<StudyPlanEntry> builder)
    {
        builder.ToTable("study_plan_entries", "study_plans",
            x => x.HasCheckConstraint("ck_study_plan_entries_minutes", "minutes BETWEEN 1 AND 1440"));

        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.StudyPlanId, x.StudiedOn });

        builder.HasOne(x => x.StudyPlan)
            .WithMany(x => x.Entries)
            .HasForeignKey(x => x.StudyPlanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
