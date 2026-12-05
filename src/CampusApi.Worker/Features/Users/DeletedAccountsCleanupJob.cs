using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Users;
using CampusApi.Data;
using CampusApi.Data.Enums.Files;
using CampusApi.Data.Enums.Messaging;
using CampusApi.Storage;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Worker.Features.Users;

public class DeletedAccountsCleanupJob(
    CampusDbContext dbContext,
    IFileStorage fileStorage,
    TimeProvider timeProvider,
    ILogger<DeletedAccountsCleanupJob> logger
)
{
    public const string JobId = "cleanup-deleted-accounts";

    public const string ErasedDisplayName = "Deleted user";

    public static readonly TimeSpan GracePeriod = TimeSpan.FromDays(30);

    private const int BatchSize = 500;

    [DisableConcurrentExecution(3600)]
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - GracePeriod;

        var accounts = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.StatusId == UserStatusEnum.PendingDeletion)
            .Select(x => new
            {
                x.Id,
                DeletedAt = x.StatusHistory
                    .Where(h => h.StatusId == UserStatusEnum.PendingDeletion)
                    .Max(h => h.CreatedAt)
            })
            .Where(x => x.DeletedAt < cutoff)
            .OrderBy(x => x.DeletedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var account in accounts)
        {
            try
            {
                await EraseAsync(account.Id, account.DeletedAt, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                logger.LogWarning(e, "Could not erase deleted account {UserId}; will retry on the next run.", account.Id);
            }
            finally
            {
                dbContext.ChangeTracker.Clear();
            }
        }
    }

    private async Task EraseAsync(Guid userId, DateTimeOffset deletedAt, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        List<string> noInterests = [];

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Claiming the row first locks it, so a sign-in can't restore the account halfway through.
        var claimed = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == userId
                && x.StatusId == UserStatusEnum.PendingDeletion
                && x.StatusHistory.Where(h => h.StatusId == UserStatusEnum.PendingDeletion).Max(h => h.CreatedAt) == deletedAt)
            .ExecuteUpdateAsync(x => x
                .SetProperty(u => u.StatusId, UserStatusEnum.Erased)
                .SetProperty(u => u.DisplayName, ErasedDisplayName)
                .SetProperty(u => u.Email, (string?)null)
                .SetProperty(u => u.EmailVerified, false)
                .SetProperty(u => u.AvatarUrl, (string?)null)
                .SetProperty(u => u.AvatarFileId, (Guid?)null)
                .SetProperty(u => u.Bio, (string?)null)
                .SetProperty(u => u.Interests, noInterests), cancellationToken);

        if (claimed == 0)
        {
            return;
        }

        dbContext.UserStatusHistories.Add(new UserStatusHistory
        {
            UserId = userId,
            StatusId = UserStatusEnum.Erased,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        var userMediaStoreId = await dbContext.Users
            .IgnoreQueryFilters()
            .Where(x => x.Id == userId)
            .Select(x => x.MediaStoreId)
            .SingleAsync(cancellationToken);

        await dbContext.ExternalLogins.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.RefreshTokens.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.DeviceTokens.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.UserSkills.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.FeatureUsages.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.ServiceTierGrants.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

        await dbContext.BlockedUsers
            .Where(x => x.UserId == userId || x.BlockedUserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.ConnectionRequests
            .Where(x => x.RequesterUserId == userId || x.ReceiverUserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.Enrollments.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

        await dbContext.UniversityEmails
            .IgnoreQueryFilters()
            .Where(x => x.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await CancelUpcomingStudySessionsAsync(userId, now, cancellationToken);

        await dbContext.CalendarEvents.Where(x => x.OwnerUserId == userId).ExecuteDeleteAsync(cancellationToken);
        await dbContext.StudySessionParticipants.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);

        var studyPlanMediaStoreIds = await dbContext.StudyPlans
            .Where(x => x.OwnerUserId == userId)
            .Select(x => x.MediaStoreId)
            .ToListAsync(cancellationToken);

        await dbContext.StudyPlans.Where(x => x.OwnerUserId == userId).ExecuteDeleteAsync(cancellationToken);

        await ClearMessagesAsync(userId, now, cancellationToken);

        var emptiedGroupMediaStoreIds = await LeaveGroupsAsync(userId, cancellationToken);

        var files = await dbContext.FileObjects
            .Where(x => (x.CreatedByUserId == userId || emptiedGroupMediaStoreIds.Contains(x.MediaStoreId))
                && x.Status != FileStatusEnum.Deleted)
            .Select(x => new { x.Id, BucketKey = x.Bucket == null ? null : x.Bucket.Key, x.StorageKey })
            .ToListAsync(cancellationToken);

        var fileIds = files.Select(x => x.Id).ToList();

        await dbContext.Conversations
            .Where(x => x.PhotoFileId != null && fileIds.Contains(x.PhotoFileId.Value))
            .ExecuteUpdateAsync(x => x
                .SetProperty(c => c.PhotoFileId, (Guid?)null)
                .SetProperty(c => c.PhotoUrl, (string?)null), cancellationToken);

        await dbContext.FileObjects
            .Where(x => fileIds.Contains(x.Id))
            .ExecuteUpdateAsync(x => x
                .SetProperty(f => f.Status, FileStatusEnum.Deleted)
                .SetProperty(f => f.DeletedAt, now), cancellationToken);

        // Storage goes last, inside the transaction: if it fails, the whole account is retried on the next run.
        foreach (var file in files)
        {
            await fileStorage.DeleteObjectAsync(file.BucketKey ?? FileBucketKeys.Staging, file.StorageKey, cancellationToken);
        }

        var bucketKeys = await dbContext.FileBuckets.Select(x => x.Key).ToListAsync(cancellationToken);

        foreach (var mediaStoreId in studyPlanMediaStoreIds.Concat(emptiedGroupMediaStoreIds).Append(userMediaStoreId))
        {
            foreach (var bucketKey in bucketKeys.Append(FileBucketKeys.Staging).Distinct())
            {
                await fileStorage.DeletePrefixAsync(bucketKey, $"{mediaStoreId}/", cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private async Task CancelUpcomingStudySessionsAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await dbContext.CalendarEvents
            .Where(x => x.StudySession!.CreatedByUserId == userId
                && x.StudySession.CanceledAt == null
                && x.StudySession.EndsAt > now)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.StudySessions
            .Where(x => x.CreatedByUserId == userId && x.CanceledAt == null && x.EndsAt > now)
            .ExecuteUpdateAsync(x => x.SetProperty(s => s.CanceledAt, now), cancellationToken);
    }

    // Messages stay in place as deleted ones, so the other people's chat history keeps its shape.
    private async Task ClearMessagesAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await dbContext.MessageReactions
            .Where(x => x.UserId == userId || x.Message!.SenderUserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.Messages
            .Where(x => x.SenderUserId == userId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(m => m.Body, string.Empty)
                .SetProperty(m => m.AttachmentFileId, (Guid?)null)
                .SetProperty(m => m.DeletedAt, m => m.DeletedAt ?? now), cancellationToken);
    }

    // Direct chats keep the erased participant; groups hand over ownership or go away when no one is left.
    private async Task<List<Guid>> LeaveGroupsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var groups = await dbContext.ConversationParticipants
            .Where(x => x.UserId == userId && x.Conversation!.Type == ConversationTypeEnum.Group)
            .Select(x => new { x.ConversationId, x.Role, x.Conversation!.MediaStoreId })
            .ToListAsync(cancellationToken);

        var emptiedMediaStoreIds = new List<Guid>();

        foreach (var group in groups)
        {
            var nextMemberId = await dbContext.ConversationParticipants
                .Where(x => x.ConversationId == group.ConversationId && x.UserId != userId)
                .OrderBy(x => x.JoinedAt)
                .Select(x => (Guid?)x.UserId)
                .FirstOrDefaultAsync(cancellationToken);

            if (nextMemberId is null)
            {
                await dbContext.Conversations.Where(x => x.Id == group.ConversationId).ExecuteDeleteAsync(cancellationToken);

                emptiedMediaStoreIds.Add(group.MediaStoreId);

                continue;
            }

            if (group.Role == ParticipantRoleEnum.Owner)
            {
                await dbContext.ConversationParticipants
                    .Where(x => x.ConversationId == group.ConversationId && x.UserId == nextMemberId)
                    .ExecuteUpdateAsync(x => x.SetProperty(p => p.Role, ParticipantRoleEnum.Owner), cancellationToken);
            }

            await dbContext.ConversationParticipants
                .Where(x => x.ConversationId == group.ConversationId && x.UserId == userId)
                .ExecuteDeleteAsync(cancellationToken);
        }

        return emptiedMediaStoreIds;
    }
}
