using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanQuestionAttemptEntityConfiguration : IEntityTypeConfiguration<StudyPlanQuestionAttempt>
{
    public void Configure(EntityTypeBuilder<StudyPlanQuestionAttempt> builder)
    {
        builder.ToTable("study_plan_question_attempts", "study_plans",
            x => x.HasCheckConstraint("ck_study_plan_question_attempts_one_response", "num_nonnulls(response_text, response_file_id, response_url) <= 1"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ResponseText).HasMaxLength(4000);
        builder.Property(x => x.ResponseUrl).HasMaxLength(2000);

        builder.HasIndex(x => new { x.StudyPlanQuestionId, x.AttemptedAt });
        builder.HasIndex(x => x.ResponseFileId).IsUnique().HasFilter("response_file_id IS NOT NULL");

        builder.HasOne(x => x.StudyPlanQuestion)
            .WithMany(x => x.Attempts)
            .HasForeignKey(x => x.StudyPlanQuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ResponseFile)
            .WithMany()
            .HasForeignKey(x => x.ResponseFileId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
