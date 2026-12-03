using Medical.Domain.Common;
using Medical.Domain.Schedules;

namespace Medical.Domain.Tests.Schedules;

public sealed class SlotGenerationTests
{
    [Fact]
    public void GenerateSlots_TwoWeeks_CreatesSlotsOnlyOnScheduledWeekday()
    {
        var schedule = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 12), 30, TestData.OpenEndedFromToday, null).Value;

        var added = schedule.GenerateSlots(TestData.Now, TestData.Today.AddDays(13), TimeZoneInfo.Utc);

        Assert.Equal(12, added);
        Assert.All(schedule.Slots, slot => Assert.Equal(DayOfWeek.Monday, slot.Range.Start.DayOfWeek));
        Assert.All(schedule.Slots, slot => Assert.Equal(TimeSpan.FromMinutes(30), slot.Range.Duration));
    }

    [Fact]
    public void GenerateSlots_CalledTwice_DoesNotDuplicateSlots()
    {
        var schedule = TestData.MondayMorningSchedule();

        var added = schedule.GenerateSlots(TestData.Now, TestData.Today.AddDays(13), TimeZoneInfo.Utc);

        Assert.Equal(0, added);
        Assert.Equal(12, schedule.Slots.Count);
    }

    [Fact]
    public void GenerateSlots_DuringWorkingHours_SkipsSlotsThatAlreadyStarted()
    {
        var tenOClock = TestData.Now.AddHours(2);
        var schedule = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 12), 30, TestData.OpenEndedFromToday, null).Value;

        var added = schedule.GenerateSlots(tenOClock, TestData.Today, TimeZoneInfo.Utc);

        Assert.Equal(3, added);
        Assert.All(schedule.Slots, slot => Assert.True(slot.Range.Start > tenOClock));
    }

    [Fact]
    public void GenerateSlots_ClinicTimeZone_ConvertsWallClockHoursToUtc()
    {
        var plusTwo = TimeZoneInfo.CreateCustomTimeZone("Test+02", TimeSpan.FromHours(2), "Test+02", "Test+02");
        var schedule = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 10), 60, TestData.OpenEndedFromToday, null).Value;

        schedule.GenerateSlots(TestData.Now.AddHours(-2), TestData.Today, plusTwo);

        var slot = Assert.Single(schedule.Slots);
        Assert.Equal(new DateTimeOffset(2030, 1, 7, 7, 0, 0, TimeSpan.Zero), slot.Range.Start);
    }

    [Fact]
    public void GenerateSlots_ValidityEndsBeforeHorizon_StopsAtValidityEnd()
    {
        var oneWeek = ValidityPeriod.Create(TestData.Today, TestData.Today.AddDays(6)).Value;
        var schedule = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 12), 30, oneWeek, null).Value;

        var added = schedule.GenerateSlots(TestData.Now, TestData.Today.AddDays(30), TimeZoneInfo.Utc);

        Assert.Equal(6, added);
    }
}
