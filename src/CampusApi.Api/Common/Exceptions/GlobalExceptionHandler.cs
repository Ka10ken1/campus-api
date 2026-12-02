using CampusApi.Api.Features.ServiceTiers.Limits;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace CampusApi.Api.Common.Exceptions;

public class GlobalExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not CampusException campusException)
        {
            return false;
        }

        var statusCode = GetStatusCode(campusException.ErrorCode);

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = ReasonPhrases.GetReasonPhrase(statusCode),
            Detail = campusException.Message,
            Extensions = { ["errorCode"] = campusException.ErrorCode.ToString() }
        };

        if (campusException is ServiceTierLimitException limitException)
        {
            problemDetails.Extensions["feature"] = limitException.Feature.ToString();
            problemDetails.Extensions["limit"] = limitException.Limit;
            problemDetails.Extensions["resetsAt"] = limitException.ResetsAt;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private static int GetStatusCode(ErrorCode errorCode)
    {
        switch (errorCode)
        {
            case ErrorCode.EntityNotFound:
                return StatusCodes.Status404NotFound;
            case ErrorCode.Unauthorized:
                return StatusCodes.Status401Unauthorized;
            case ErrorCode.BadRequest:
                return StatusCodes.Status400BadRequest;
            case ErrorCode.Conflict:
                return StatusCodes.Status409Conflict;
            case ErrorCode.Forbidden:
            case ErrorCode.ServiceTierLimitReached:
                return StatusCodes.Status403Forbidden;
            case ErrorCode.TooManyRequests:
                return StatusCodes.Status429TooManyRequests;
            default:
                return StatusCodes.Status500InternalServerError;
        }
    }
}
