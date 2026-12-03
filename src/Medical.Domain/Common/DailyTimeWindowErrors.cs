namespace Medical.Domain.Common;

public static class DailyTimeWindowErrors
{
    public static readonly Error EndNotAfterStart =
        Error.Validation("hours.end-not-after-start", "The end time must be after the start time.");
}
