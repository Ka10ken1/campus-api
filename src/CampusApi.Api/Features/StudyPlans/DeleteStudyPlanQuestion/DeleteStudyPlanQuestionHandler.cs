using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Data;
using CampusApi.Data.Entities.StudyPlans;
using CampusApi.Storage;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampusApi.Api.Features.StudyPlans.Shared;
using CampusApi.Api.Features.Files.Shared;

namespace CampusApi.Api.Features.StudyPlans.DeleteStudyPlanQuestion;

public class DeleteStudyPlanQuestionHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser,
    IStudyPlanLocks studyPlanLocks,
    IFileService fileService
) : ICommandHandler<DeleteStudyPlanQuestionCommand, Unit>
{
    public async Task<Unit> Handle(DeleteStudyPlanQuestionCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var question = await dbContext.StudyPlanQuestions
            .Include(x => x.StudyPlanTopic!.StudyPlan)
            .SingleOrDefaultAsync(x => x.Id == command.QuestionId
                && x.StudyPlanTopicId == command.TopicId
                && x.StudyPlanTopic!.StudyPlanId == command.PlanId
                && x.StudyPlanTopic.StudyPlan!.OwnerUserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(question, nameof(StudyPlanQuestion), command.QuestionId);

        var topic = question.StudyPlanTopic!;

        await studyPlanLocks.EnsureEditableAsync(topic.StudyPlan!, cancellationToken);

        var answerFileIds = await dbContext.StudyPlanQuestionAnswers
            .Where(x => x.StudyPlanQuestionId == question.Id && x.FileId != null)
            .Select(x => x.FileId!.Value)
            .ToListAsync(cancellationToken);

        var responseFileIds = await dbContext.StudyPlanQuestionAttempts
            .Where(x => x.StudyPlanQuestionId == question.Id && x.ResponseFileId != null)
            .Select(x => x.ResponseFileId!.Value)
            .ToListAsync(cancellationToken);

        var files = await fileService.MarkDeletedAsync([.. answerFileIds, .. responseFileIds], cancellationToken);

        dbContext.StudyPlanQuestions.Remove(question);
        topic.UpdatedAt = now;
        topic.StudyPlan!.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        await fileService.DeleteObjectsAsync(files, cancellationToken);

        return Unit.Value;
    }
}
