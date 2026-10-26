using MediatR;

namespace CampusApi.Api.Common.Messaging;

public interface IQuery<out TResponse> : IRequest<TResponse>;
