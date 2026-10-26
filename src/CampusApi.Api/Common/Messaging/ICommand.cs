using MediatR;

namespace CampusApi.Api.Common.Messaging;

public interface ICommand<out TResponse> : IRequest<TResponse>;
