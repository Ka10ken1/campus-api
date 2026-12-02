using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.StudySessions.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Calendar;
using CampusApi.Data.Enums.Calendar;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.StudySessions.GetStudySession;

public class GetStudySessionHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetStudySessionQuery, StudySessionResponse>
{
    public async Task<StudySessionResponse> Handle(GetStudySessionQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var session = await dbContext.StudySessions
            .Where(x => x.Id == query.SessionId && (x.Conversation!.Participants.Any(p => p.UserId == userId) || x.Participants.Any(p => p.UserId == userId)))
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
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(session, nameof(StudySession), query.SessionId);

        return session;
    }
}
