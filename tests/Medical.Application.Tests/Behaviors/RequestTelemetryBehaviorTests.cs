using System.Diagnostics.Metrics;
using Medical.Application.Behaviors;
using Medical.Application.Common;
using Medical.Domain.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;

namespace Medical.Application.Tests.Behaviors;

public sealed class RequestTelemetryBehaviorTests : IDisposable
{
    private readonly ServiceProvider services = new ServiceCollection().AddMetrics().BuildServiceProvider();

    [Fact]
    public async Task Handle_FailedRequest_CountsItWithRequestNameAndErrorCode()
    {
        var meterFactory = services.GetRequiredService<IMeterFactory>();
        using var requests = new MetricCollector<long>(meterFactory, ApplicationTelemetry.Name, "medical.application.requests");
        var behavior = new RequestTelemetryBehavior<AnyCallerRequest, Result>(new ApplicationTelemetry(meterFactory), TimeProvider.System);

        await behavior.Handle(new AnyCallerRequest("x"), _ => Task.FromResult<Result>(ApplicationErrors.PermissionDenied), CancellationToken.None);

        var measurement = Assert.Single(requests.GetMeasurementSnapshot());
        Assert.Equal(1, measurement.Value);
        Assert.Equal(nameof(AnyCallerRequest), measurement.Tags["medical.request"]);
        Assert.Equal("permission-denied", measurement.Tags["medical.outcome"]);
    }

    [Fact]
    public async Task Handle_SuccessfulRequest_RecordsDurationWithSuccessOutcome()
    {
        var meterFactory = services.GetRequiredService<IMeterFactory>();
        using var durations = new MetricCollector<double>(meterFactory, ApplicationTelemetry.Name, "medical.application.request.duration");
        var behavior = new RequestTelemetryBehavior<AnyCallerRequest, Result>(new ApplicationTelemetry(meterFactory), TimeProvider.System);

        await behavior.Handle(new AnyCallerRequest("x"), _ => Task.FromResult(Result.Success()), CancellationToken.None);

        var measurement = Assert.Single(durations.GetMeasurementSnapshot());
        Assert.True(measurement.Value >= 0);
        Assert.Equal("success", measurement.Tags["medical.outcome"]);
    }

    public void Dispose() => services.Dispose();
}
