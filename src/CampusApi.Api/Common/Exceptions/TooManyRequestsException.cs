namespace CampusApi.Api.Common.Exceptions;

public class TooManyRequestsException(string message) : CampusException(ErrorCode.TooManyRequests, message);
