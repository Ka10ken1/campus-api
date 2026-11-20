using CampusApi.Api.Features.StudyPlans.CreateStudyPlanQuestion;
using CampusApi.Api.Features.StudyPlans.CreateStudyPlanQuestionAttempt;
using CampusApi.Api.Features.StudyPlans.DeleteStudyPlanQuestion;
using CampusApi.Api.Features.StudyPlans.Dtos;
using CampusApi.Api.Features.StudyPlans.GetStudyPlanQuestions;
using CampusApi.Api.Features.StudyPlans.ReorderStudyPlanQuestions;
using CampusApi.Api.Features.StudyPlans.UpdateStudyPlanQuestion;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CampusApi.Api.Features.StudyPlans;

[Authorize]
[ApiController]
[Route("study-plans/{planId:guid}/topics/{topicId:guid}/questions")]
public class StudyPlanQuestionsController(
    ISender sender
) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StudyPlanQuestionResponse>>> GetQuestions(Guid planId, Guid topicId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetStudyPlanQuestionsQuery(planId, topicId), cancellationToken);

        return Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult<StudyPlanQuestionResponse>> CreateQuestion(Guid planId, Guid topicId, SaveStudyPlanQuestionRequest request, CancellationToken cancellationToken)
    {
        var command = new CreateStudyPlanQuestionCommand(planId, topicId, request.Type, request.Title, request.Explanation, request.Answers);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpPut("{questionId:guid}")]
    public async Task<ActionResult<StudyPlanQuestionResponse>> UpdateQuestion(Guid planId, Guid topicId, Guid questionId, SaveStudyPlanQuestionRequest request, CancellationToken cancellationToken)
    {
        var command = new UpdateStudyPlanQuestionCommand(planId, topicId, questionId, request.Type, request.Title, request.Explanation, request.Answers);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }

    [HttpDelete("{questionId:guid}")]
    public async Task<IActionResult> DeleteQuestion(Guid planId, Guid topicId, Guid questionId, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteStudyPlanQuestionCommand(planId, topicId, questionId), cancellationToken);

        return NoContent();
    }

    [HttpPut("order")]
    public async Task<IActionResult> ReorderQuestions(Guid planId, Guid topicId, ReorderStudyPlanItemsRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new ReorderStudyPlanQuestionsCommand(planId, topicId, request.Ids), cancellationToken);

        return NoContent();
    }

    [HttpPost("{questionId:guid}/attempts")]
    public async Task<ActionResult<StudyPlanQuestionAttemptResponse>> CreateAttempt(
        Guid planId,
        Guid topicId,
        Guid questionId,
        CreateStudyPlanQuestionAttemptRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateStudyPlanQuestionAttemptCommand(
            planId,
            topicId,
            questionId,
            request.AnswerIds,
            request.ResponseText,
            request.ResponseFileId,
            request.ResponseUrl,
            request.IsCorrect);

        var response = await sender.Send(command, cancellationToken);

        return Ok(response);
    }
}
