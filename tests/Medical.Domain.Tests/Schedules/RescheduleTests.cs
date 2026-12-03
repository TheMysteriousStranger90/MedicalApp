using Medical.Domain.Schedules;

namespace Medical.Domain.Tests.Schedules;

public sealed class RescheduleTests
{
    private static readonly DateOnly Horizon = TestData.Today.AddDays(13);

    [Fact]
    public void Reschedule_BookedSlotOutsideNewHours_ReturnsErrorAndKeepsPattern()
    {
        var schedule = TestData.MondayMorningSchedule();
        schedule.BookSlot(TestData.FirstFreeSlot(schedule).Id, TestData.PatientId, TestData.Fee, null, TestData.Now);

        var result = schedule.Reschedule(DayOfWeek.Monday, TestData.Hours(13, 16), 30, TestData.Now, Horizon, TimeZoneInfo.Utc);

        Assert.Equal(ScheduleErrors.BookedSlotsOutsideNewHours, result.Error);
        Assert.Equal(TestData.Hours(9, 12), schedule.Hours);
        Assert.Equal(12, schedule.Slots.Count);
    }

    [Fact]
    public void Reschedule_BookedSlotMovedToAnotherDay_ReturnsError()
    {
        var schedule = TestData.MondayMorningSchedule();
        schedule.BookSlot(TestData.FirstFreeSlot(schedule).Id, TestData.PatientId, TestData.Fee, null, TestData.Now);

        var result = schedule.Reschedule(DayOfWeek.Tuesday, TestData.Hours(9, 12), 30, TestData.Now, Horizon, TimeZoneInfo.Utc);

        Assert.Equal(ScheduleErrors.BookedSlotsOutsideNewHours, result.Error);
    }

    [Fact]
    public void Reschedule_BookedSlotInsideNewHours_KeepsBookingAndRegeneratesFreeSlots()
    {
        var schedule = TestData.MondayMorningSchedule();
        var booked = TestData.FirstFreeSlot(schedule);
        var appointment = schedule.BookSlot(booked.Id, TestData.PatientId, TestData.Fee, null, TestData.Now).Value;

        var result = schedule.Reschedule(DayOfWeek.Monday, TestData.Hours(9, 11), 60, TestData.Now, Horizon, TimeZoneInfo.Utc);

        Assert.True(result.IsSuccess);
        Assert.Contains(schedule.Slots, slot => slot.AppointmentId == appointment.Id);
        var free = schedule.Slots.Where(slot => !slot.IsBooked).ToList();
        Assert.All(free, slot => Assert.Equal(TimeSpan.FromMinutes(60), slot.Range.Duration));
        Assert.All(free, slot => Assert.False(slot.Range.Overlaps(booked.Range)));
        Assert.Equal(3, free.Count);
    }

    [Fact]
    public void Reschedule_InvalidSlotDuration_ReturnsError()
    {
        var schedule = TestData.MondayMorningSchedule();

        var result = schedule.Reschedule(DayOfWeek.Monday, TestData.Hours(9, 12), 0, TestData.Now, Horizon, TimeZoneInfo.Utc);

        Assert.Equal(ScheduleErrors.InvalidSlotDuration, result.Error);
    }
}
