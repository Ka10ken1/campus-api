using CampusApi.Api.Features.Groups.AddGroupMembers;
using CampusApi.Api.Features.Groups.CreateGroup;
using CampusApi.Api.Features.Groups.DeleteGroup;
using CampusApi.Api.Features.Groups.Dtos;
using CampusApi.Api.Features.Groups.GetGroup;
using CampusApi.Api.Features.Groups.RemoveGroupMember;
using CampusApi.Api.Features.Groups.RemoveGroupPhoto;
using CampusApi.Api.Features.Groups.SetGroupPhoto;
using CampusApi.Api.Features.Groups.UpdateGroup;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.Groups;

[Authorize]
[ApiController]
[Route("groups")]
public class GroupsController(
    ISender sender
) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<GroupResponse>> CreateGroup(CreateGroupRequest request, CancellationToken cancellationToken)
    {
        var groupId = await sender.Send(new CreateGroupCommand(request.Name, request.Description, request.MemberIds), cancellationToken);

        var response = await sender.Send(new GetGroupQuery(groupId), cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GroupResponse>> GetGroup(Guid id, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetGroupQuery(id), cancellationToken);

        return Ok(response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateGroup(Guid id, UpdateGroupRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new UpdateGroupCommand(id, request.Name, request.Description), cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteGroup(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteGroupCommand(id), cancellationToken);

        return NoContent();
    }

    [HttpPut("{id:guid}/photo")]
    public async Task<ActionResult<GroupResponse>> SetPhoto(Guid id, SetGroupPhotoRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new SetGroupPhotoCommand(id, request.FileId), cancellationToken);

        var response = await sender.Send(new GetGroupQuery(id), cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{id:guid}/photo")]
    public async Task<ActionResult<GroupResponse>> RemovePhoto(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveGroupPhotoCommand(id), cancellationToken);

        var response = await sender.Send(new GetGroupQuery(id), cancellationToken);

        return Ok(response);
    }

    [HttpPost("{id:guid}/members")]
    public async Task<IActionResult> AddMembers(Guid id, AddGroupMembersRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new AddGroupMembersCommand(id, request.UserIds), cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveGroupMemberCommand(id, userId), cancellationToken);

        return NoContent();
    }
}
