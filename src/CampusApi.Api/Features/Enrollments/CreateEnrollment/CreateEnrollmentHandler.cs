using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.Enrollments.Dtos;
using CampusApi.Api.Features.FieldsOfStudy.Dtos;
using CampusApi.Api.Features.Universities.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using Microsoft.EntityFrameworkCore;

namespace CampusApi.Api.Features.Enrollments.CreateEnrollment;

public class CreateEnrollmentHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    ICurrentUser currentUser
) : ICommandHandler<CreateEnrollmentCommand, EnrollmentResponse>
{
    private const int MinStartYear = 1950;

    public async Task<EnrollmentResponse> Handle(CreateEnrollmentCommand command, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        Validate(command, now.Year);

        var universityEmail = await dbContext.UniversityEmails
            .Include(x => x.University)
            .SingleOrDefaultAsync(x => x.Id == command.UniversityEmailId && x.UserId == userId, cancellationToken);

        EntityNotFoundException.ThrowIfNull(universityEmail, nameof(UniversityEmail), command.UniversityEmailId);

        if (universityEmail.VerifiedAt is null)
        {
            throw new BadRequestException("This university email is not verified.");
        }

        var fieldOfStudy = await dbContext.FieldsOfStudy
            .SingleOrDefaultAsync(x => x.Id == command.FieldOfStudyId && x.IsActive, cancellationToken);

        EntityNotFoundException.ThrowIfNull(fieldOfStudy, nameof(FieldOfStudy), command.FieldOfStudyId);

        var hasActiveEnrollment = await dbContext.Enrollments
            .AnyAsync(x => x.UserId == userId && x.EndedAt == null, cancellationToken);

        if (hasActiveEnrollment)
        {
            throw new ConflictException("You already have an active enrollment.");
        }

        var enrollment = new Enrollment
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            UniversityId = universityEmail.UniversityId,
            UniversityEmailId = universityEmail.Id,
            FieldOfStudyId = fieldOfStudy.Id,
            DegreeLevel = command.DegreeLevel,
            StartYear = command.StartYear,
            ExpectedGraduationYear = command.ExpectedGraduationYear
        };

        dbContext.Enrollments.Add(enrollment);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            throw new ConflictException("You already have an active enrollment.");
        }

        return new EnrollmentResponse
        {
            Id = enrollment.Id,
            University = new UniversityResponse
            {
                Id = enrollment.UniversityId,
                Name = universityEmail.University!.Name
            },
            FieldOfStudy = new FieldOfStudyResponse
            {
                Id = fieldOfStudy.Id,
                Name = fieldOfStudy.Name
            },
            DegreeLevel = enrollment.DegreeLevel,
            StartYear = enrollment.StartYear,
            ExpectedGraduationYear = enrollment.ExpectedGraduationYear
        };
    }

    private static void Validate(CreateEnrollmentCommand command, int currentYear)
    {
        if (!Enum.IsDefined(command.DegreeLevel))
        {
            throw new BadRequestException("Invalid degree level.");
        }

        if (command.StartYear < MinStartYear || command.StartYear > currentYear + 1)
        {
            throw new BadRequestException("Invalid start year.");
        }

        if (command.ExpectedGraduationYear is not null && command.ExpectedGraduationYear < command.StartYear)
        {
            throw new BadRequestException("Expected graduation year cannot be before the start year.");
        }
    }
}
