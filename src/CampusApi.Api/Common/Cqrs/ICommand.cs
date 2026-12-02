using MediatR;

namespace CampusApi.Api.Common.Cqrs;

public interface ICommand<out TResponse> : IRequest<TResponse>;
