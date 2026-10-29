using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Users.DeactivateAccount;

public record DeactivateAccountCommand : ICommand<Unit>;
