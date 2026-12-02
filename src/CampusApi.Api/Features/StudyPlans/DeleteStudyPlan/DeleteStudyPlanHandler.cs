using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlan;

public class DeleteStudyPlanHandler(
    CampusDbContext dbContext,
    ICurrentUser currentUser,
    IFileService fileService
) : ICommandHandler<DeleteStudyPlanCommand, Unit>
{
    public async Task<Unit> Handle(DeleteStudyPlanCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;

        var plan = await dbContext.StudyPlans
            .SingleOrDefaultAsync(x => x.Id == command.PlanId && x.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(plan, nameof(StudyPlan), command.PlanId);

        await using (var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken))
        {
            dbContext.StudyPlans.Remove(plan);

            await dbContext.SaveChangesAsync(cancellationToken);
            await fileService.MarkMediaStoreDeletedAsync(plan.MediaStoreId, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }

        await fileService.DeleteMediaStoreObjectsAsync(plan.MediaStoreId, cancellationToken);

        return Unit.Value;
    }
}
