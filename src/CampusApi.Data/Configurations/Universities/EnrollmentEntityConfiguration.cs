using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Configurations.Universities;

public class EnrollmentEntityConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("enrollments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.DegreeLevel).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(x => x.UserId).IsUnique().HasFilter("ended_at IS NULL").HasDatabaseName("ux_enrollments_user_id_active");
        builder.HasIndex(x => new { x.UniversityId, x.FieldOfStudyId });

        builder.HasOne(x => x.User)
            .WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.University)
            .WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.UniversityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.UniversityEmail)
            .WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.UniversityEmailId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FieldOfStudy)
            .WithMany(x => x.Enrollments)
            .HasForeignKey(x => x.FieldOfStudyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
