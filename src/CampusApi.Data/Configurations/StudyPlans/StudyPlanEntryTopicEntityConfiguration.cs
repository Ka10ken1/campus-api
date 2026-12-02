using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanEntryTopicEntityConfiguration : IEntityTypeConfiguration<StudyPlanEntryTopic>
{
    public void Configure(EntityTypeBuilder<StudyPlanEntryTopic> builder)
    {
        builder.ToTable("study_plan_entry_topics", "study_plans");

        builder.HasKey(x => new { x.StudyPlanEntryId, x.StudyPlanTopicId });

        builder.HasIndex(x => x.StudyPlanTopicId);

        builder.HasOne(x => x.StudyPlanEntry)
            .WithMany(x => x.Topics)
            .HasForeignKey(x => x.StudyPlanEntryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.StudyPlanTopic)
            .WithMany(x => x.EntryTopics)
            .HasForeignKey(x => x.StudyPlanTopicId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
