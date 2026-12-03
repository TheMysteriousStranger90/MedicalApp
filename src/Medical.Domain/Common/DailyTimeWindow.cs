namespace Medical.Domain.Common;

/// <summary>Wall-clock hours within one day [Start, End), in the clinic's time zone.</summary>
public sealed record DailyTimeWindow
{
    private DailyTimeWindow(TimeOnly start, TimeOnly end)
    {
        Start = start;
        End = end;
    }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public TimeSpan Duration => End - Start;

    public static Result<DailyTimeWindow> Create(TimeOnly start, TimeOnly end) =>
        start < end ? new DailyTimeWindow(start, end) : DailyTimeWindowErrors.EndNotAfterStart;

    public bool Overlaps(DailyTimeWindow other) => Start < other.End && other.Start < End;

    public bool Contains(TimeOnly start, TimeOnly end) => Start <= start && end <= End;
}
