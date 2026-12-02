using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Enums.Moderation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Moderation;

public class UserReportEntityConfiguration : IEntityTypeConfiguration<UserReport>
{
    public void Configure(EntityTypeBuilder<UserReport> builder)
    {
        builder.ToTable("user_reports", x => x.HasCheckConstraint("ck_user_reports_not_self", "reporter_user_id <> reported_user_id"));

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Reason).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).HasDefaultValue(UserReportStatusEnum.Open);
        builder.Property(x => x.Details).HasMaxLength(1000);
        builder.Property(x => x.MessageBody).HasMaxLength(2000);
        builder.Property(x => x.ReviewNote).HasMaxLength(1000);

        builder.HasIndex(x => new { x.Status, x.CreatedAt });

        builder.HasOne(x => x.ReporterUser)
            .WithMany()
            .HasForeignKey(x => x.ReporterUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ReportedUser)
            .WithMany()
            .HasForeignKey(x => x.ReportedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ReviewedByUser)
            .WithMany()
            .HasForeignKey(x => x.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.Message)
            .WithMany()
            .HasForeignKey(x => x.MessageId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
