using CampusApi.Data.Enums.Users;

namespace CampusApi.Data.Entities.Users;

public class UserStatusHistory
{
    public long Id { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public UserStatusEnum StatusId { get; set; }
    public UserStatus? Status { get; set; }

    public Guid? ChangedByUserId { get; set; }
    public User? ChangedByUser { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
