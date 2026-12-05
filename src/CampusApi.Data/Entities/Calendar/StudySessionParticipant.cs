using CampusApi.Data.Entities.Users;
using CampusApi.Data.Enums.Calendar;

namespace CampusApi.Data.Entities.Calendar;

public class StudySessionParticipant
{
    public Guid StudySessionId { get; set; }
    public StudySession? StudySession { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public RsvpStatusEnum Status { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
}
