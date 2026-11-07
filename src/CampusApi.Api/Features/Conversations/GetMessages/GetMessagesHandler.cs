using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Conversations.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Messaging;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Conversations.GetMessages;

public class GetMessagesHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser
) : IQueryHandler<GetMessagesQuery, MessagesResponse>
{
    private const int MaxLimit = 100;

    public async Task<MessagesResponse> Handle(GetMessagesQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        if (query.Limit is < 1 or > MaxLimit)
        {
            throw new BadRequestException($"Limit must be between 1 and {MaxLimit}.");
        }

        var isParticipant = await dbContext.ConversationParticipants
            .AnyAsync(x => x.ConversationId == query.ConversationId && x.UserId == userId, cancellationToken);

        if (!isParticipant)
        {
            EntityNotFoundException.Throw(nameof(Conversation), query.ConversationId);
        }

        var messages = dbContext.Messages.Where(x => x.ConversationId == query.ConversationId);

        if (query.Before is not null)
        {
            var before = await dbContext.Messages
                .Where(x => x.Id == query.Before && x.ConversationId == query.ConversationId)
                .Select(x => new { x.Id, x.CreatedAt })
                .SingleOrDefaultAsync(cancellationToken);

            EntityNotFoundException.ThrowIfNull(before, nameof(Message), query.Before);

            messages = messages.Where(x => EF.Functions.LessThan(
                ValueTuple.Create(x.CreatedAt, x.Id),
                ValueTuple.Create(before.CreatedAt, before.Id)));
        }

        var items = await messages
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(query.Limit + 1)
            .Select(x => new MessageResponse
            {
                Id = x.Id,
                ConversationId = x.ConversationId,
                SenderId = x.SenderId,
                Body = x.Body,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new MessagesResponse
        {
            Items = items.Take(query.Limit).ToList(),
            HasMore = items.Count > query.Limit
        };
    }
}
