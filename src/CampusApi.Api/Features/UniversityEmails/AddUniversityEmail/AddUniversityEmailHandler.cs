using System.Net.Mail;
using CampusApi.Api.Common.Email;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Messaging;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.UniversityEmails.Dtos;
using CampusApi.Data;
using CampusApi.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CampusApi.Api.Features.UniversityEmails.AddUniversityEmail;

public class AddUniversityEmailHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    IEmailSender emailSender,
    ICurrentUser currentUser,
    IOptions<UniversityEmailOptions> options
) : ICommandHandler<AddUniversityEmailCommand, UniversityEmailResponse>
{
    private record UniversityMatch(Guid Id, string Name);

    public async Task<UniversityEmailResponse> Handle(AddUniversityEmailCommand command, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var userId = currentUser.UserId;
        var now = timeProvider.GetUtcNow();

        var userExists = await dbContext.Users.AnyAsync(x => x.Id == userId, cancellationToken);

        if (!userExists)
        {
            EntityNotFoundException.Throw(nameof(User), userId);
        }

        var (email, normalizedEmail, domain) = ParseEmail(command.Email);

        var university = await FindUniversityAsync(domain, cancellationToken);

        var universityEmail = await dbContext.UniversityEmails
            .SingleOrDefaultAsync(x => x.NormalizedEmail == normalizedEmail, cancellationToken);

        if (universityEmail is null)
        {
            universityEmail = new UniversityEmail
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                UniversityId = university.Id,
                Email = email,
                NormalizedEmail = normalizedEmail
            };

            dbContext.UniversityEmails.Add(universityEmail);
        }
        else
        {
            if (universityEmail.UserId != userId)
            {
                throw new ConflictException("This university email is already registered.");
            }

            if (universityEmail.VerifiedAt is not null)
            {
                throw new ConflictException("This university email is already verified.");
            }

            if (universityEmail.LastSentAt is not null
                && universityEmail.LastSentAt.Value.AddSeconds(settings.ResendCooldownSeconds) > now)
            {
                throw new TooManyRequestsException("Please wait before requesting another verification email.");
            }
        }

        var code = VerificationCode.Generate();

        universityEmail.VerificationCodeHash = VerificationCode.Hash(universityEmail.Id, code);
        universityEmail.CodeExpiresAt = now.AddMinutes(settings.CodeLifetimeMinutes);
        universityEmail.VerificationAttempts = 0;
        universityEmail.LastSentAt = now;

        await emailSender.SendAsync(
            universityEmail.Email,
            "Your Campus verification code",
            $"Your Campus verification code is {code}.{Environment.NewLine}It expires in {settings.CodeLifetimeMinutes} minutes. If you didn't request it, you can ignore this email.",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UniversityEmailResponse
        {
            Id = universityEmail.Id,
            Email = universityEmail.Email,
            UniversityName = university.Name,
            IsVerified = false
        };
    }

    private async Task<UniversityMatch> FindUniversityAsync(string domain, CancellationToken cancellationToken)
    {
        var candidates = GetDomainCandidates(domain);

        var match = await dbContext.UniversityDomains
            .Where(x => x.IsActive && x.University!.IsActive && candidates.Contains(x.Domain))
            .OrderByDescending(x => x.Domain.Length)
            .Select(x => new UniversityMatch(x.UniversityId, x.University!.Name))
            .FirstOrDefaultAsync(cancellationToken);

        if (match is null)
        {
            throw new BadRequestException("This email domain does not belong to a supported university.");
        }

        return match;
    }

    private static (string Email, string NormalizedEmail, string Domain) ParseEmail(string value)
    {
        var trimmed = value.Trim();

        if (!MailAddress.TryCreate(trimmed, out var address) || address.Address != trimmed)
        {
            throw new BadRequestException("Invalid email address.");
        }

        var domain = address.Host.ToLowerInvariant();
        var normalizedEmail = $"{address.User.ToLowerInvariant()}@{domain}";

        return (address.Address, normalizedEmail, domain);
    }

    // "cs.uni.edu" -> ["cs.uni.edu", "uni.edu", "edu"], so a subdomain matches its parent on a dot boundary only.
    private static List<string> GetDomainCandidates(string domain)
    {
        var parts = domain.Split('.');
        var candidates = new List<string>();

        for (var i = 0; i < parts.Length; i++)
        {
            candidates.Add(string.Join('.', parts[i..]));
        }

        return candidates;
    }
}
