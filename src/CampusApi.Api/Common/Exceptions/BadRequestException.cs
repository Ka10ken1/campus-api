namespace CampusApi.Api.Common.Exceptions;

public class BadRequestException(string message) : CampusException(ErrorCode.BadRequest, message);
