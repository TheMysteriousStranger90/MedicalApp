using Grpc.Core;
using Grpc.Health.V1;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Medical.Client.Backend;

/// <summary>Ready only while the gRPC service reports SERVING (grpc.health.v1).</summary>
internal sealed class BackendHealthCheck(Health.HealthClient health, TimeProvider timeProvider) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await health.CheckAsync(
                new HealthCheckRequest(),
                deadline: timeProvider.GetUtcNow().UtcDateTime.AddSeconds(3),
                cancellationToken: cancellationToken);
            return response.Status == HealthCheckResponse.Types.ServingStatus.Serving
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy($"Backend reports {response.Status}.");
        }
        catch (RpcException exception)
        {
            return HealthCheckResult.Unhealthy($"Backend unreachable: {exception.StatusCode}.");
        }
    }
}
