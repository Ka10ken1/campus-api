using CampusApi.Api.Common.Paging;
using CampusApi.Api.Features.ServiceTiers.Limits;
using CampusApi.Api.Features.Users.DeactivateAccount;
using CampusApi.Api.Features.Users.DiscoverUsers;
using CampusApi.Api.Features.Users.DeleteAccount;
using CampusApi.Api.Features.Users.Dtos;
using CampusApi.Api.Features.Users.GetDiscoveryMap;
using CampusApi.Api.Features.Users.GetUserInfo;
using CampusApi.Api.Features.Users.GetUserProfile;
using CampusApi.Api.Features.Users.RemoveAvatar;
using CampusApi.Api.Features.Users.SetAvatar;
using CampusApi.Api.Features.Users.UpdatePrivacySettings;
using CampusApi.Api.Features.Users.UpdateProfile;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusApi.Data.Enums.ServiceTiers;

namespace CampusApi.Api.Features.Users;

[Authorize]
[ApiController]
public class UsersController(
    ISender sender
) : ControllerBase
{
    [HttpGet("userInfo")]
    public async Task<ActionResult<UserInfoResponse>> GetUserInfo(CancellationToken cancellationToken)
    {
        var userInfo = await sender.Send(new GetUserInfoQuery(), cancellationToken);

        return Ok(userInfo);
    }

    [HttpPut("users/me/avatar")]
    public async Task<ActionResult<UserInfoResponse>> SetAvatar(SetAvatarRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new SetAvatarCommand(request.FileId), cancellationToken);

        var userInfo = await sender.Send(new GetUserInfoQuery(), cancellationToken);

        return Ok(userInfo);
    }

    [HttpDelete("users/me/avatar")]
    public async Task<ActionResult<UserInfoResponse>> RemoveAvatar(CancellationToken cancellationToken)
    {
        await sender.Send(new RemoveAvatarCommand(), cancellationToken);

        var userInfo = await sender.Send(new GetUserInfoQuery(), cancellationToken);

        return Ok(userInfo);
    }

    [HttpGet("users")]
    public async Task<ActionResult<PagedResponse<UserSummaryResponse>>> DiscoverUsers([FromQuery] DiscoverUsersRequest request, CancellationToken cancellationToken)
    {
        var query = new DiscoverUsersQuery(
            DiscoveryScope.Nearby,
            request.UniversityId,
            request.FieldOfStudyId,
            request.DegreeLevel,
            request.Interest,
            request.Search,
            request.Page,
            request.PageSize);

        var response = await sender.Send(query, cancellationToken);

        return Ok(response);
    }

    [HttpGet("users/all-universities")]
    [ServiceTierLimit(FeatureEnum.CrossUniversityDiscovery)]
    public async Task<ActionResult<PagedResponse<UserSummaryResponse>>> DiscoverUsersAcrossUniversities([FromQuery] DiscoverUsersRequest request, CancellationToken cancellationToken)
    {
        var query = new DiscoverUsersQuery(
            DiscoveryScope.AllUniversities,
            request.UniversityId,
            request.FieldOfStudyId,
            request.DegreeLevel,
            request.Interest,
            request.Search,
            request.Page,
            request.PageSize);

        var response = await sender.Send(query, cancellationToken);

        return Ok(response);
    }

    [HttpGet("users/map")]
    public async Task<ActionResult<DiscoveryMapResponse>> GetDiscoveryMap([FromQuery] DiscoveryMapRequest request, CancellationToken cancellationToken)
    {
        var map = await sender.Send(
            new GetDiscoveryMapQuery(request.FieldOfStudyId, request.DegreeLevel, request.Interest, request.Search),
            cancellationToken);

        return Ok(map);
    }

    [HttpGet("users/{id:guid}")]
    public async Task<ActionResult<UserProfileResponse>> GetUserProfile(Guid id, CancellationToken cancellationToken)
    {
        var profile = await sender.Send(new GetUserProfileQuery(id), cancellationToken);

        return Ok(profile);
    }

    [HttpPut("users/me/profile")]
    public async Task<ActionResult<UserInfoResponse>> UpdateProfile(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateProfileCommand(
            request.DisplayName,
            request.Bio,
            request.Interests,
            request.CanTeach,
            request.WantsToLearn);

        await sender.Send(command, cancellationToken);

        var userInfo = await sender.Send(new GetUserInfoQuery(), cancellationToken);

        return Ok(userInfo);
    }

    [HttpPut("users/me/privacy")]
    public async Task<ActionResult<PrivacySettingsResponse>> UpdatePrivacySettings(UpdatePrivacySettingsRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdatePrivacySettingsCommand(request.ProfileVisibility, request.MessagePermission);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPost("users/me/deactivate")]
    public async Task<IActionResult> DeactivateAccount(CancellationToken cancellationToken)
    {
        await sender.Send(new DeactivateAccountCommand(), cancellationToken);

        return NoContent();
    }

    [HttpDelete("users/me")]
    public async Task<IActionResult> DeleteAccount(CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteAccountCommand(), cancellationToken);

        return NoContent();
    }
}
