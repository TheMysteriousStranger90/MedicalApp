using MediatR;
using Medical.Domain.Common;

namespace Medical.Application.Abstractions.Messaging;

/// <summary>A request that changes state and returns no value.</summary>
public interface ICommand : IRequest<Result>;
