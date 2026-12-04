using Grpc.Core;
using Grpc.Core.Interceptors;
using Medical.Client.Configuration;
using Microsoft.Extensions.Options;

namespace Medical.Client.Backend;

/// <summary>
/// Every call gets a deadline and is cancelled when the browser request is aborted, unless the caller set its own.
/// A hung backend then costs at most one deadline, not a thread for ever.
/// </summary>
internal sealed class CallDefaultsInterceptor(
    IHttpContextAccessor httpContextAccessor,
    TimeProvider timeProvider,
    IOptions<BackendOptions> options) : Interceptor
{
    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
        TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        ArgumentNullException.ThrowIfNull(continuation);

        var callOptions = context.Options;
        if (callOptions.Deadline is null)
        {
            callOptions = callOptions.WithDeadline(timeProvider.GetUtcNow().UtcDateTime + options.Value.CallTimeout);
        }

        if (!callOptions.CancellationToken.CanBeCanceled && httpContextAccessor.HttpContext is { } httpContext)
        {
            callOptions = callOptions.WithCancellationToken(httpContext.RequestAborted);
        }

        return continuation(request, new ClientInterceptorContext<TRequest, TResponse>(context.Method, context.Host, callOptions));
    }
}
