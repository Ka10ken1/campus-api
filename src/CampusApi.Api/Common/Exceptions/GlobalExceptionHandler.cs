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

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = ReasonPhrases.GetReasonPhrase(statusCode),
                Detail = campusException.Message,
                Extensions = { ["errorCode"] = campusException.ErrorCode.ToString() }
            }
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
                return StatusCodes.Status403Forbidden;
            case ErrorCode.TooManyRequests:
                return StatusCodes.Status429TooManyRequests;
            default:
                return StatusCodes.Status500InternalServerError;
        }
    }
}
