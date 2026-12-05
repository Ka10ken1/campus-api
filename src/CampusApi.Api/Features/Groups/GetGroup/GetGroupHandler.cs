using CampusApi.Data.Enums.Users;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Groups.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Groups.GetGroup;

public class GetGroupHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetGroupQuery, GroupResponse>
{
    public async Task<GroupResponse> Handle(GetGroupQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var group = await dbContext.ConversationParticipants
            .IgnoreQueryFilters()
            .Where(x => x.ConversationId == query.GroupId
                && x.UserId == userId
                && x.Conversation!.Type == ConversationTypeEnum.Group)
            .Select(x => new GroupResponse
            {
                Id = x.ConversationId,
                Name = x.Conversation!.Name!,
                Description = x.Conversation.Description,
                PhotoUrl = x.Conversation.PhotoUrl,
                MyRole = x.Role,
                CreatedAt = x.Conversation.CreatedAt,
                Members = x.Conversation.Participants
                    .OrderBy(p => p.JoinedAt)
                    .Select(p => new GroupMemberResponse
                    {
                        UserId = p.UserId,
                        DisplayName = p.User!.DisplayName,
                        AvatarUrl = p.User.AvatarUrl,
                        IsDeactivated = p.User.StatusId != UserStatusEnum.Active,
                        Role = p.Role,
                        JoinedAt = p.JoinedAt
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        EntityNotFoundException.ThrowIfNull(group, nameof(Conversation), query.GroupId);

        return group;
    }
}
