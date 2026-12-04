using System.Globalization;
using System.Threading.RateLimiting;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Google.Rpc;
using Medical.GrpcService.Grpc;
using Medical.Infrastructure.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using GrpcStatusCode = Grpc.Core.StatusCode;

namespace Medical.GrpcService.Security;

internal static class RateLimitingExtensions
{
    private const string RateLimitedCode = "rate-limited";

    public static IServiceCollection AddMedicalRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitingOptions>().BindConfiguration(RateLimitingOptions.SectionName);
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitingOptions>>((limiter, settings) =>
        {
            var limits = settings.Value;
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = WriteRejectionAsync;

            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                RateLimitPartition.GetTokenBucketLimiter(CallerKey(http), _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = limits.GeneralTokenLimit,
                    TokensPerPeriod = limits.GeneralTokensPerPeriod,
                    ReplenishmentPeriod = limits.GeneralReplenishmentPeriod,
                    QueueLimit = 0
                }));

            limiter.AddPolicy(RateLimitPolicies.Auth, http =>
                RateLimitPartition.GetFixedWindowLimiter(IpKey(http), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limits.AuthPermitLimit,
                    Window = limits.AuthWindow,
                    QueueLimit = 0
                }));
        });

        return services;
    }

    private static string CallerKey(HttpContext http) =>
        http.User.FindFirst(MedicalClaimTypes.Subject)?.Value is { } userId ? $"user:{userId}" : IpKey(http);

    private static string IpKey(HttpContext http) => $"ip:{http.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";

    /// <summary>
    /// gRPC clients expect a gRPC status, not a bare HTTP 429: answer with a trailers-only response carrying
    /// RESOURCE_EXHAUSTED and <see cref="ErrorInfo"/> "rate-limited", plus Retry-After for well-behaved clients.
    /// </summary>
    private static ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var response = context.HttpContext.Response;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        if (context.HttpContext.Request.ContentType?.StartsWith("application/grpc", StringComparison.OrdinalIgnoreCase) == true)
        {
            const string message = "Too many requests. Retry later.";
            var status = new Google.Rpc.Status
            {
                Code = (int)GrpcStatusCode.ResourceExhausted,
                Message = message,
                Details = { Any.Pack(new ErrorInfo { Reason = RateLimitedCode, Domain = ErrorMapping.ErrorDomain }) }
            };

            response.StatusCode = StatusCodes.Status200OK;
            response.ContentType = "application/grpc";
            response.Headers["grpc-status"] = status.Code.ToString(CultureInfo.InvariantCulture);
            response.Headers["grpc-message"] = message;
            response.Headers["grpc-status-details-bin"] = Convert.ToBase64String(status.ToByteArray());
        }

        return ValueTask.CompletedTask;
    }
}
