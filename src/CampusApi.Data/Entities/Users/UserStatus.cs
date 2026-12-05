using CampusApi.Data.Enums.Users;

namespace CampusApi.Data.Entities.Users;

public class UserStatus
{
    public UserStatusEnum Id { get; set; }
    public required string Name { get; set; }
}
