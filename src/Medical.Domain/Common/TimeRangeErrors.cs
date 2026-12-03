namespace Medical.Domain.Common;

public static class TimeRangeErrors
{
    public static readonly Error EndNotAfterStart =
        Error.Validation("time-range.end-not-after-start", "The end must be after the start.");
}
