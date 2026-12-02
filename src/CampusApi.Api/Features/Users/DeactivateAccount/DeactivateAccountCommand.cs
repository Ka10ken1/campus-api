using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Users.DeactivateAccount;

public record DeactivateAccountCommand : ICommand<Unit>;
