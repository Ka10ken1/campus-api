using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanQuestionEntityConfiguration : IEntityTypeConfiguration<StudyPlanQuestion>
{
    public void Configure(EntityTypeBuilder<StudyPlanQuestion> builder)
    {
        builder.ToTable("study_plan_questions", "study_plans");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title).HasMaxLength(1000).IsRequired();
        builder.Property(x => x.Explanation).HasMaxLength(4000);

        builder.HasIndex(x => new { x.StudyPlanTopicId, x.OrderIndex });

        builder.HasOne(x => x.StudyPlanTopic)
            .WithMany(x => x.Questions)
            .HasForeignKey(x => x.StudyPlanTopicId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
