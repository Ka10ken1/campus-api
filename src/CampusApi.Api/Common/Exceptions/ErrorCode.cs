namespace CampusApi.Api.Common.Exceptions;

public enum ErrorCode
{
    EntityNotFound,
    Unauthorized,
    BadRequest,
    Conflict,
    Forbidden,
    TooManyRequests,
    ServiceTierLimitReached
}
