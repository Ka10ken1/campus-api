namespace CampusApi.Api.Common.Exceptions;

public class ForbiddenException(string message) : CampusException(ErrorCode.Forbidden, message);
