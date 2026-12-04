using Medical.Domain.Common;

namespace Medical.Domain.Tests.Common;

public sealed class TimeRangeTests
{
    private static readonly DateTimeOffset Nine = new(2030, 1, 7, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_EndNotAfterStart_ReturnsError()
    {
        var result = TimeRange.Create(Nine, Nine);

        Assert.Equal(TimeRangeErrors.EndNotAfterStart, result.Error);
    }

    [Fact]
    public void Create_OffsetTimes_NormalizesToUtc()
    {
        var localNine = new DateTimeOffset(2030, 1, 7, 11, 0, 0, TimeSpan.FromHours(2));

        var range = TimeRange.Create(localNine, localNine.AddMinutes(30)).Value;

        Assert.Equal(TimeSpan.Zero, range.Start.Offset);
        Assert.Equal(Nine, range.Start);
    }

    [Fact]
    public void Overlaps_AdjacentRanges_ReturnsFalse()
    {
        var first = TimeRange.Create(Nine, Nine.AddMinutes(30)).Value;
        var second = TimeRange.Create(Nine.AddMinutes(30), Nine.AddMinutes(60)).Value;

        var overlaps = first.Overlaps(second);

        Assert.False(overlaps);
    }

    [Fact]
    public void Overlaps_IntersectingRanges_ReturnsTrue()
    {
        var first = TimeRange.Create(Nine, Nine.AddMinutes(30)).Value;
        var second = TimeRange.Create(Nine.AddMinutes(15), Nine.AddMinutes(45)).Value;

        var overlaps = first.Overlaps(second);

        Assert.True(overlaps);
    }
}
