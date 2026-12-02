using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.Users.RemoveAvatar;

public class RemoveAvatarHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IFileService fileService
) : ICommandHandler<RemoveAvatarCommand, Unit>
{
    public async Task<Unit> Handle(RemoveAvatarCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var user = await dbContext.Users.SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(user, nameof(User), userId);

        var files = await fileService.MarkDeletedAsync(user.AvatarFileId is { } fileId ? [fileId] : [], cancellationToken);

        user.AvatarFileId = null;
        user.AvatarUrl = null;

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(files, cancellationToken);

        return Unit.Value;
    }
}
