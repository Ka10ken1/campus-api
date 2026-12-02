using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanTopicEntityConfiguration : IEntityTypeConfiguration<StudyPlanTopic>
{
    public void Configure(EntityTypeBuilder<StudyPlanTopic> builder)
    {
        builder.ToTable("study_plan_topics", "study_plans",
            x => x.HasCheckConstraint("ck_study_plan_topics_estimated_minutes", "estimated_minutes IS NULL OR estimated_minutes > 0"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(2000);

        builder.HasIndex(x => new { x.StudyPlanId, x.OrderIndex });

        builder.HasOne(x => x.StudyPlan)
            .WithMany(x => x.Topics)
            .HasForeignKey(x => x.StudyPlanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
