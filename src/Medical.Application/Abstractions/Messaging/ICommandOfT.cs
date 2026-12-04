using MediatR;
using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Messaging;

/// <summary>A request that changes state and returns <typeparamref name="TResponse"/>.</summary>
public interface ICommand<TResponse> : IRequest<Result<TResponse>>;
