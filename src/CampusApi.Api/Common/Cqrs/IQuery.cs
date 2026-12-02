using MediatR;

namespace CampusApi.Api.Common.Cqrs;

public interface IQuery<out TResponse> : IRequest<TResponse>;
