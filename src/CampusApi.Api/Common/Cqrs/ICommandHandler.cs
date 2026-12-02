using MediatR;

namespace CampusApi.Api.Common.Cqrs;

public interface ICommandHandler<in TCommand, TResponse> : IRequestHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>;
