using CampusApi.Data.Entities.Auth;
using CampusApi.Data.Entities.Calendar;
using CampusApi.Data.Entities.Connections;
using CampusApi.Data.Entities.Files;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Entities.Moderation;
using CampusApi.Data.Entities.Notifications;
using CampusApi.Data.Entities.Policies;
using CampusApi.Data.Entities.ServiceTiers;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Entities.Users;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Data;

public class CampusDbContext(DbContextOptions<CampusDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<UserStatus> UserStatuses { get; set; }
    public DbSet<UserStatusHistory> UserStatusHistories { get; set; }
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
    public DbSet<MessageReaction> MessageReactions { get; set; }
    public DbSet<Reaction> Reactions { get; set; }
    public DbSet<BlockedUser> BlockedUsers { get; set; }
    public DbSet<ConnectionRequest> ConnectionRequests { get; set; }
    public DbSet<Skill> Skills { get; set; }
    public DbSet<UserSkill> UserSkills { get; set; }
    public DbSet<FileBucket> FileBuckets { get; set; }
    public DbSet<FileObject> FileObjects { get; set; }
    public DbSet<CalendarEvent> CalendarEvents { get; set; }
    public DbSet<StudySession> StudySessions { get; set; }
    public DbSet<StudySessionParticipant> StudySessionParticipants { get; set; }
    public DbSet<UserReport> UserReports { get; set; }
    public DbSet<DeviceToken> DeviceTokens { get; set; }
    public DbSet<AdminAction> AdminActions { get; set; }
    public DbSet<Feature> Features { get; set; }
    public DbSet<ServiceTier> ServiceTiers { get; set; }
    public DbSet<ServiceTierLimit> ServiceTierLimits { get; set; }
    public DbSet<ServiceTierGrant> ServiceTierGrants { get; set; }
    public DbSet<FeatureUsage> FeatureUsages { get; set; }
    public DbSet<StudyPlan> StudyPlans { get; set; }
    public DbSet<StudyPlanTopic> StudyPlanTopics { get; set; }
    public DbSet<StudyPlanTopicAttachment> StudyPlanTopicAttachments { get; set; }
    public DbSet<StudyPlanEntry> StudyPlanEntries { get; set; }
    public DbSet<StudyPlanEntryTopic> StudyPlanEntryTopics { get; set; }
    public DbSet<StudyPlanQuestion> StudyPlanQuestions { get; set; }
    public DbSet<StudyPlanQuestionAnswer> StudyPlanQuestionAnswers { get; set; }
    public DbSet<StudyPlanQuestionAttempt> StudyPlanQuestionAttempts { get; set; }
    public DbSet<StudyPlanQuestionAttemptAnswer> StudyPlanQuestionAttemptAnswers { get; set; }
    public DbSet<Policy> Policies { get; set; }
    public DbSet<AcceptedPolicy> AcceptedPolicies { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusDbContext).Assembly);

        modelBuilder.AddInboxStateEntity(entity => entity.ToTable("inbox_states"));
        modelBuilder.AddOutboxMessageEntity(entity => entity.ToTable("outbox_messages"));
        modelBuilder.AddOutboxStateEntity(entity => entity.ToTable("outbox_states"));
    }
}
