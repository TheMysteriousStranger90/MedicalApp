using System.Reflection;
using MediatR;
using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Behaviors;

/// <summary>
/// Every request needs an authenticated caller unless it is marked <see cref="AllowAnonymousAttribute"/>;
/// <see cref="RequireRolesAttribute"/> narrows it to roles. Ownership of data is checked by the handlers.
/// </summary>
internal sealed class AuthorizationBehavior<TRequest, TResponse>(ICurrentUser currentUser) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IFailureFactory<TResponse>
{
    private static readonly bool AllowsAnonymous = typeof(TRequest).GetCustomAttribute<AllowAnonymousAttribute>() is not null;

    private static readonly IReadOnlyList<string> RequiredRoles =
        typeof(TRequest).GetCustomAttribute<RequireRolesAttribute>()?.Roles ?? [];

    public Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        if (AllowsAnonymous)
        {
            return next(cancellationToken);
        }

        if (!currentUser.IsAuthenticated)
        {
            return Task.FromResult(TResponse.CreateFailure(ApplicationErrors.Unauthenticated));
        }

        if (RequiredRoles.Count > 0 && !RequiredRoles.Any(currentUser.IsInRole))
        {
            return Task.FromResult(TResponse.CreateFailure(ApplicationErrors.PermissionDenied));
        }

        return next(cancellationToken);
    }
}
