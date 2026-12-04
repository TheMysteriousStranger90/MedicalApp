using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Medical.Application.Common;

/// <summary>
/// Traces and metrics of use cases. Tags stay low-cardinality: the request type and the outcome
/// ("success" or a stable error code), never ids or personal data.
/// </summary>
public sealed class ApplicationTelemetry
{
    public const string Name = "Medical.Application";

    internal static readonly ActivitySource ActivitySource = new(Name);

    private readonly Counter<long> requests;
    private readonly Histogram<double> duration;

    public ApplicationTelemetry(IMeterFactory meterFactory)
    {
        ArgumentNullException.ThrowIfNull(meterFactory);

        var meter = meterFactory.Create(Name);
        requests = meter.CreateCounter<long>(
            "medical.application.requests", "{request}", "Use cases handled, by request type and outcome.");
        duration = meter.CreateHistogram<double>(
            "medical.application.request.duration",
            "s",
            "Time to handle a use case, including validation and persistence.",
            advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5] });
    }

    internal void Record(string request, string outcome, TimeSpan elapsed)
    {
        var tags = new TagList { { "medical.request", request }, { "medical.outcome", outcome } };
        requests.Add(1, tags);
        duration.Record(elapsed.TotalSeconds, tags);
    }
}
