using System.Diagnostics;
using MediatR;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Behaviors;

/// <summary>Outermost behavior: one span and one measurement per use case, whatever the outcome.</summary>
internal sealed class RequestTelemetryBehavior<TRequest, TResponse>(ApplicationTelemetry telemetry, TimeProvider timeProvider)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        using var activity = ApplicationTelemetry.ActivitySource.StartActivity(RequestName, ActivityKind.Internal);
        activity?.SetTag("medical.request", RequestName);
        var started = timeProvider.GetTimestamp();

        var response = await next(cancellationToken);

        // Expected failures are outcomes, not errors: the span status stays unset and carries the code instead.
        var outcome = response.IsSuccess ? "success" : response.Error.Code;
        activity?.SetTag("medical.outcome", outcome);
        telemetry.Record(RequestName, outcome, timeProvider.GetElapsedTime(started));
        return response;
    }
}
