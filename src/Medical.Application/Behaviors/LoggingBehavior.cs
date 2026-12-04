using MediatR;
using Medical.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Medical.Application.Behaviors;

/// <summary>Logs the name, duration and outcome of every request; never its payload, which may hold personal data.</summary>
internal sealed partial class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger, TimeProvider timeProvider)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        var started = timeProvider.GetTimestamp();
        var response = await next(cancellationToken);
        var elapsed = timeProvider.GetElapsedTime(started).TotalMilliseconds;
        var requestName = typeof(TRequest).Name;

        if (response.IsSuccess)
        {
            LogSucceeded(logger, requestName, elapsed);
        }
        else
        {
            LogFailed(logger, requestName, response.Error.Code, elapsed);
        }

        return response;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{RequestName} succeeded in {ElapsedMilliseconds:0.0} ms")]
    private static partial void LogSucceeded(ILogger logger, string requestName, double elapsedMilliseconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "{RequestName} failed with {ErrorCode} in {ElapsedMilliseconds:0.0} ms")]
    private static partial void LogFailed(ILogger logger, string requestName, string errorCode, double elapsedMilliseconds);
}
