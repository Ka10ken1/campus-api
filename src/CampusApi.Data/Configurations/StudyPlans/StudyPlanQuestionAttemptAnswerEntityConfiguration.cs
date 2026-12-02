using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanQuestionAttemptAnswerEntityConfiguration : IEntityTypeConfiguration<StudyPlanQuestionAttemptAnswer>
{
    public void Configure(EntityTypeBuilder<StudyPlanQuestionAttemptAnswer> builder)
    {
        builder.ToTable("study_plan_question_attempt_answers", "study_plans");

        builder.HasKey(x => new { x.StudyPlanQuestionAttemptId, x.StudyPlanQuestionAnswerId });

        builder.HasIndex(x => x.StudyPlanQuestionAnswerId);

        builder.HasOne(x => x.StudyPlanQuestionAttempt)
            .WithMany(x => x.SelectedAnswers)
            .HasForeignKey(x => x.StudyPlanQuestionAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.StudyPlanQuestionAnswer)
            .WithMany()
            .HasForeignKey(x => x.StudyPlanQuestionAnswerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
