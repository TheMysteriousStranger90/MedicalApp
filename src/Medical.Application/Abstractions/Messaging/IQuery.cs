using MediatR;
using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Messaging;

/// <summary>A request that reads state without changing it.</summary>
public interface IQuery<TResponse> : IRequest<Result<TResponse>>;
