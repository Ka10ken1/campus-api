using CampusApi.Data;
using CampusApi.Data.Entities.Universities;
using CampusApi.Data.Entities.Users;
using System.Net.Mail;
using CampusApi.Api.Common.Exceptions;
using CampusApi.Api.Common.Extensions;
using CampusApi.Api.Common.Cqrs;
using CampusApi.Api.Common.Security;
using CampusApi.Api.Features.UniversityEmails.Dtos;
using CampusApi.Messaging.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using CampusApi.Api.Features.UniversityEmails.Shared;

namespace CampusApi.Api.Features.UniversityEmails.AddUniversityEmail;

public class AddUniversityEmailHandler(
    CampusDbContext dbContext,
    TimeProvider timeProvider,
    IPublishEndpoint publishEndpoint,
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

        var takenByOthers = await dbContext.UniversityEmails
            .AnyAsync(x => x.NormalizedEmail == normalizedEmail && x.VerifiedAt != null && x.UserId != userId, cancellationToken);

        if (takenByOthers)
        {
            throw new ConflictException("This university email is already registered.");
        }

        var code = VerificationCode.Generate();
        var codeLifetime = now.AddMinutes(settings.CodeLifetimeMinutes);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var universityEmail = await dbContext.UniversityEmails
            .SingleOrDefaultAsync(x => x.UserId == userId && x.NormalizedEmail == normalizedEmail, cancellationToken);

        if (universityEmail is null)
        {
            universityEmail = new UniversityEmail
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                UniversityId = university.Id,
                Email = email,
                NormalizedEmail = normalizedEmail,
                LastSentAt = now,
                CodeExpiresAt = codeLifetime
            };

            universityEmail.VerificationCodeHash = VerificationCode.Hash(universityEmail.Id, code);

            dbContext.UniversityEmails.Add(universityEmail);
        }
        else
        {
            if (universityEmail.VerifiedAt is not null)
            {
                throw new ConflictException("This university email is already verified.");
            }

            var codeHash = VerificationCode.Hash(universityEmail.Id, code);
            var cooldownStart = now.AddSeconds(-settings.ResendCooldownSeconds);

            var updated = await dbContext.UniversityEmails
                .Where(x => x.Id == universityEmail.Id
                    && x.VerifiedAt == null
                    && (x.LastSentAt == null || x.LastSentAt <= cooldownStart))
                .ExecuteUpdateAsync(x => x
                    .SetProperty(e => e.VerificationCodeHash, codeHash)
                    .SetProperty(e => e.CodeExpiresAt, codeLifetime)
                    .SetProperty(e => e.VerificationAttempts, 0)
                    .SetProperty(e => e.LastSentAt, now), cancellationToken);

            if (updated == 0)
            {
                throw new TooManyRequestsException("Please wait before requesting another verification email.");
            }
        }

        await publishEndpoint.Publish(new UniversityEmailVerificationRequestedMessage
        {
            Email = universityEmail.Email,
            Code = code,
            CodeExpiresAt = codeLifetime
        }, cancellationToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            throw new TooManyRequestsException("Please wait before requesting another verification email.");
        }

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
        // "+tag" aliases deliver to the same mailbox, so they must not count as different addresses.
        var localPart = address.User.ToLowerInvariant();
        var plusIndex = localPart.IndexOf('+');

        if (plusIndex == 0)
        {
            throw new BadRequestException("Invalid email address.");
        }

        if (plusIndex > 0)
        {
            localPart = localPart[..plusIndex];
        }

        var normalizedEmail = $"{localPart}@{domain}";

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
