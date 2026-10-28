namespace CampusApi.Api.Common.Exceptions;

public class ConflictException(string message) : CampusException(ErrorCode.Conflict, message);
