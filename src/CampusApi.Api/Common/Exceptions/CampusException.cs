namespace CampusApi.Api.Common.Exceptions;

public class CampusException(ErrorCode errorCode, string message) : Exception(message)
{
    public ErrorCode ErrorCode { get; } = errorCode;
}
