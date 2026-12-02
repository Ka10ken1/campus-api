using CampusApi.Api.Common.Cqrs;
using MediatR;

namespace CampusApi.Api.Features.Users.DeleteAccount;

public record DeleteAccountCommand : ICommand<Unit>;
