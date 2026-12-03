namespace Medical.Domain.Common;

/// <summary>A half-open interval of instants [Start, End).</summary>
public sealed record TimeRange
{
    private TimeRange(DateTimeOffset start, DateTimeOffset end)
    {
        Start = start;
        End = end;
    }

    public DateTimeOffset Start { get; }

    public DateTimeOffset End { get; }

    public TimeSpan Duration => End - Start;

    public static Result<TimeRange> Create(DateTimeOffset start, DateTimeOffset end) =>
        start < end ? new TimeRange(start.ToUniversalTime(), end.ToUniversalTime()) : TimeRangeErrors.EndNotAfterStart;

    public bool Overlaps(TimeRange other) => Start < other.End && other.Start < End;
}
