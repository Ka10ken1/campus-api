namespace CampusApi.Api.Common.Security;

public interface ICurrentUser
{
    Guid UserId { get; }
}
