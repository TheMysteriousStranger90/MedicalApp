using System.Reflection;
using Medical.Application.Common;
using Medical.Infrastructure.Outbox;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Medical.GrpcService.Extensions;

internal static class OpenTelemetryExtensions
{
    private const string ServiceName = "Medical.GrpcService";

    /// <summary>
    /// Traces, metrics and logs through one OpenTelemetry pipeline. Export is switched on by the standard
    /// OTEL_EXPORTER_OTLP_ENDPOINT variable (an OTel Collector, Aspire Dashboard, Grafana, ...); without it nothing leaves the process.
    /// </summary>
    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var version = typeof(OpenTelemetryExtensions).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";

        var telemetry = services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(ServiceName, serviceVersion: version)
                .AddAttributes([new KeyValuePair<string, object>("deployment.environment.name", environment.EnvironmentName)]))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options => options.Filter = IsWorthTracing)
                .AddSqlClientInstrumentation()
                .AddSource(ApplicationTelemetry.Name, OutboxTelemetry.Name))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddMeter(
                    "System.Runtime",
                    "Grpc.AspNetCore.Server",
                    "Microsoft.EntityFrameworkCore",
                    "Microsoft.AspNetCore.RateLimiting",
                    ApplicationTelemetry.Name,
                    OutboxTelemetry.Name))
            .WithLogging();

        if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            telemetry.UseOtlpExporter();
        }

        return services;
    }

    /// <summary>Probes and tooling would drown the real traffic.</summary>
    private static bool IsWorthTracing(HttpContext context) =>
        !context.Request.Path.StartsWithSegments("/health")
        && !context.Request.Path.StartsWithSegments("/grpc.health.v1.Health")
        && !context.Request.Path.StartsWithSegments("/grpc.reflection.v1alpha.ServerReflection")
        && !context.Request.Path.StartsWithSegments("/grpc.reflection.v1.ServerReflection");
}
