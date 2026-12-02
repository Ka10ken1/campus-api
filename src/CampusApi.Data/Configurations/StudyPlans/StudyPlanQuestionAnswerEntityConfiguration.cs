using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanQuestionAnswerEntityConfiguration : IEntityTypeConfiguration<StudyPlanQuestionAnswer>
{
    public void Configure(EntityTypeBuilder<StudyPlanQuestionAnswer> builder)
    {
        builder.ToTable("study_plan_question_answers", "study_plans",
            x => x.HasCheckConstraint("ck_study_plan_question_answers_one_value", "num_nonnulls(text, file_id, url) = 1"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Text).HasMaxLength(4000);
        builder.Property(x => x.Url).HasMaxLength(2000);

        builder.HasIndex(x => new { x.StudyPlanQuestionId, x.OrderIndex });
        builder.HasIndex(x => x.FileId).IsUnique().HasFilter("file_id IS NOT NULL");

        builder.HasOne(x => x.StudyPlanQuestion)
            .WithMany(x => x.Answers)
            .HasForeignKey(x => x.StudyPlanQuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.File)
            .WithMany()
            .HasForeignKey(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
