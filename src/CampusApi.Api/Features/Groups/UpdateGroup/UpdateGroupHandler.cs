using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Common.Validation;
using CampusApi.Api.Features.Conversations.Realtime;
using CampusApi.Data;
using MediatR;
using CampusApi.Api.Features.Groups.Shared;

namespace CampusApi.Api.Features.Groups.UpdateGroup;

public class UpdateGroupHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IGroupAccess groupAccess,
    IChatNotifier chatNotifier
) : ICommandHandler<UpdateGroupCommand, Unit>
{
    public async Task<Unit> Handle(UpdateGroupCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var name = TextRules.Required(command.Name, "Group name", GroupLimits.NameMaxLength);
        var description = TextRules.Optional(command.Description, "Description", GroupLimits.DescriptionMaxLength);

        var membership = await groupAccess.GetAsOwnerAsync(command.GroupId, userId, cancellationToken);

        membership.Group.Name = name;
        membership.Group.Description = description;

        await dbContext.SaveChangesAsync(cancellationToken);

        await chatNotifier.GroupChangedAsync(membership.MemberIds, command.GroupId);

        return Unit.Value;
    }
}
