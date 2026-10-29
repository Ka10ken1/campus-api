using CampusApi.Api.Common.Messaging;
using MediatR;

namespace CampusApi.Api.Features.Users.DeleteAccount;

public record DeleteAccountCommand : ICommand<Unit>;
