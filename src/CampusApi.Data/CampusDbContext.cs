using CampusApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Data;

public class CampusDbContext(DbContextOptions<CampusDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<ExternalLogin> ExternalLogins { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<University> Universities { get; set; }
    public DbSet<UniversityDomain> UniversityDomains { get; set; }
    public DbSet<UniversityEmail> UniversityEmails { get; set; }
    public DbSet<FieldOfStudy> FieldsOfStudy { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<Conversation> Conversations { get; set; }
    public DbSet<ConversationParticipant> ConversationParticipants { get; set; }
    public DbSet<Message> Messages { get; set; }
    public DbSet<BlockedUser> BlockedUsers { get; set; }
    public DbSet<ConnectionRequest> ConnectionRequests { get; set; }
    public DbSet<Skill> Skills { get; set; }
    public DbSet<UserSkill> UserSkills { get; set; }
    public DbSet<FileBucket> FileBuckets { get; set; }
    public DbSet<FileObject> FileObjects { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusDbContext).Assembly);
    }
}
