using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudySessions.Dtos;
using CampusApi.Data;
using CampusApi.Data.Enums.Calendar;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudySessions.Shared;

namespace CampusApi.Api.Features.StudySessions.GetStudySessionInvitations;

public class GetStudySessionInvitationsHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : IQueryHandler<GetStudySessionInvitationsQuery, List<StudySessionResponse>>
{
    public async Task<List<StudySessionResponse>> Handle(GetStudySessionInvitationsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        return await dbContext.StudySessions
            .Where(x => x.CanceledAt == null
                && x.EndsAt > now
                && x.Participants.Any(p => p.UserId == userId && p.Status == RsvpStatusEnum.Invited))
            .OrderBy(x => x.StartsAt)
            .ThenBy(x => x.Id)
            .Take(StudySessionLimits.MaxUpcomingPerConversation)
            .Select(x => new StudySessionResponse
            {
                Id = x.Id,
                ConversationId = x.ConversationId,
                CreatedById = x.CreatedByUserId,
                Title = x.Title,
                Location = x.Location,
                OnlineUrl = x.OnlineUrl,
                StartsAt = x.StartsAt,
                EndsAt = x.EndsAt,
                IsCanceled = x.CanceledAt != null,
                MyStatus = x.Participants
                    .Where(p => p.UserId == userId)
                    .Select(p => (RsvpStatusEnum?)p.Status)
                    .FirstOrDefault(),
                Participants = x.Participants
                    .OrderBy(p => p.RespondedAt)
                    .Select(p => new StudySessionParticipantResponse
                    {
                        UserId = p.UserId,
                        DisplayName = p.User!.DisplayName,
                        AvatarUrl = p.User.AvatarUrl,
                        Status = p.Status
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);
    }
}
