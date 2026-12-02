using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudySessions.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Calendar;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudySessions.Shared;

namespace CampusApi.Api.Features.StudySessions.GetConversationStudySessions;

public class GetConversationStudySessionsHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : IQueryHandler<GetConversationStudySessionsQuery, List<StudySessionResponse>>
{
    public async Task<List<StudySessionResponse>> Handle(GetConversationStudySessionsQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var isParticipant = await dbContext.ConversationParticipants
            .AnyAsync(x => x.ConversationId == query.ConversationId && x.UserId == userId, cancellationToken);

        if (!isParticipant)
        {
            EntityNotFoundException.Throw(nameof(Conversation), query.ConversationId);
        }

        return await dbContext.StudySessions
            .Where(x => x.ConversationId == query.ConversationId && x.CanceledAt == null && x.EndsAt > now)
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
