using Medical.Domain.Common;

namespace Medical.Domain.Tests.Common;

public sealed class ValidityPeriodTests
{
    private static readonly DateOnly January1 = new(2030, 1, 1);

    [Fact]
    public void Create_EndBeforeStart_ReturnsError()
    {
        var result = ValidityPeriod.Create(January1, January1.AddDays(-1));

        Assert.Equal(ValidityPeriodErrors.EndBeforeStart, result.Error);
    }

    [Fact]
    public void Overlaps_OpenEndedPeriodAndLaterPeriod_ReturnsTrue()
    {
        var openEnded = ValidityPeriod.Create(January1, null).Value;
        var later = ValidityPeriod.Create(January1.AddYears(1), January1.AddYears(1).AddDays(7)).Value;

        var overlaps = openEnded.Overlaps(later);

        Assert.True(overlaps);
    }

    [Fact]
    public void Overlaps_DisjointPeriods_ReturnsFalse()
    {
        var january = ValidityPeriod.Create(January1, January1.AddDays(30)).Value;
        var march = ValidityPeriod.Create(January1.AddMonths(2), null).Value;

        var overlaps = january.Overlaps(march);

        Assert.False(overlaps);
    }
}
