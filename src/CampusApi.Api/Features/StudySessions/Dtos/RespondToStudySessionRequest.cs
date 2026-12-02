using CampusApi.Data.Enums.Calendar;

namespace CampusApi.Api.Features.StudySessions.Dtos;

public record RespondToStudySessionRequest(RsvpStatusEnum Status);
