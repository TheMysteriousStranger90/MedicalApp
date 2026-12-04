using Medical.Domain.Schedules;

namespace Medical.Domain.Tests.Schedules;

public sealed class ScheduleCreationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(121)]
    public void Create_SlotDurationOutOfRange_ReturnsInvalidSlotDuration(int minutes)
    {
        var result = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 12), minutes, TestData.OpenEndedFromToday, null);

        Assert.Equal(ScheduleErrors.InvalidSlotDuration, result.Error);
    }

    [Fact]
    public void Create_SlotLongerThanWorkingHours_ReturnsInvalidSlotDuration()
    {
        var result = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 10), 90, TestData.OpenEndedFromToday, null);

        Assert.Equal(ScheduleErrors.InvalidSlotDuration, result.Error);
    }

    [Fact]
    public void Create_UndefinedDayOfWeek_ReturnsInvalidDayOfWeek()
    {
        var result = Schedule.Create(TestData.DoctorId, (DayOfWeek)7, TestData.Hours(9, 12), 30, TestData.OpenEndedFromToday, null);

        Assert.Equal(ScheduleErrors.InvalidDayOfWeek, result.Error);
    }

    [Fact]
    public void ConflictsWith_SameDoctorDayAndOverlappingHours_ReturnsTrue()
    {
        var morning = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 12), 30, TestData.OpenEndedFromToday, null).Value;
        var lateMorning = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(11, 13), 30, TestData.OpenEndedFromToday, null).Value;

        var conflicts = morning.ConflictsWith(lateMorning);

        Assert.True(conflicts);
    }

    [Fact]
    public void ConflictsWith_DifferentDay_ReturnsFalse()
    {
        var monday = Schedule.Create(TestData.DoctorId, DayOfWeek.Monday, TestData.Hours(9, 12), 30, TestData.OpenEndedFromToday, null).Value;
        var tuesday = Schedule.Create(TestData.DoctorId, DayOfWeek.Tuesday, TestData.Hours(9, 12), 30, TestData.OpenEndedFromToday, null).Value;

        var conflicts = monday.ConflictsWith(tuesday);

        Assert.False(conflicts);
    }
}
