using CampusApi.Data.Entities.StudyPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.StudyPlans;

public class StudyPlanTopicAttachmentEntityConfiguration : IEntityTypeConfiguration<StudyPlanTopicAttachment>
{
    public void Configure(EntityTypeBuilder<StudyPlanTopicAttachment> builder)
    {
        builder.ToTable("study_plan_topic_attachments", "study_plans");

        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.StudyPlanTopicId, x.CreatedAt });
        builder.HasIndex(x => x.FileId).IsUnique();

        builder.HasOne(x => x.StudyPlanTopic)
            .WithMany(x => x.Attachments)
            .HasForeignKey(x => x.StudyPlanTopicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.File)
            .WithMany()
            .HasForeignKey(x => x.FileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
