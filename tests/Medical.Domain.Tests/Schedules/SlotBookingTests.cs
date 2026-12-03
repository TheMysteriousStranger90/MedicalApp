using Medical.Domain.Appointments;
using Medical.Domain.Patients;
using Medical.Domain.Schedules;

namespace Medical.Domain.Tests.Schedules;

public sealed class SlotBookingTests
{
    [Fact]
    public void BookSlot_FreeFutureSlot_CreatesScheduledAppointmentForSlot()
    {
        var schedule = TestData.MondayMorningSchedule();
        var slot = TestData.FirstFreeSlot(schedule);

        var result = schedule.BookSlot(slot.Id, TestData.PatientId, TestData.Fee, "Headache", TestData.Now);

        var appointment = result.Value;
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Equal(slot.Range, appointment.Period);
        Assert.Equal(TestData.Fee, appointment.Fee);
        Assert.Equal(appointment.Id, slot.AppointmentId);
    }

    [Fact]
    public void BookSlot_FreeFutureSlot_RaisesAppointmentBooked()
    {
        var schedule = TestData.MondayMorningSchedule();
        var slot = TestData.FirstFreeSlot(schedule);

        var appointment = schedule.BookSlot(slot.Id, TestData.PatientId, TestData.Fee, null, TestData.Now).Value;

        var booked = Assert.IsType<AppointmentBooked>(Assert.Single(appointment.DomainEvents));
        Assert.Equal(appointment.Id, booked.AppointmentId);
        Assert.Equal(slot.Range.Start, booked.StartsAt);
    }

    [Fact]
    public void BookSlot_SlotAlreadyBooked_ReturnsSlotAlreadyBooked()
    {
        var schedule = TestData.MondayMorningSchedule();
        var slot = TestData.FirstFreeSlot(schedule);
        schedule.BookSlot(slot.Id, TestData.PatientId, TestData.Fee, null, TestData.Now);

        var second = schedule.BookSlot(slot.Id, PatientId.New(), TestData.Fee, null, TestData.Now);

        Assert.Equal(ScheduleErrors.SlotAlreadyBooked, second.Error);
    }

    [Fact]
    public void BookSlot_SlotAlreadyStarted_ReturnsSlotInPast()
    {
        var schedule = TestData.MondayMorningSchedule();
        var slot = TestData.FirstFreeSlot(schedule);

        var result = schedule.BookSlot(slot.Id, TestData.PatientId, TestData.Fee, null, slot.Range.Start);

        Assert.Equal(ScheduleErrors.SlotInPast, result.Error);
    }

    [Fact]
    public void BookSlot_ScheduleNotAvailable_ReturnsNotAvailable()
    {
        var schedule = TestData.MondayMorningSchedule();
        schedule.ChangeAvailability(false);

        var result = schedule.BookSlot(TestData.FirstFreeSlot(schedule).Id, TestData.PatientId, TestData.Fee, null, TestData.Now);

        Assert.Equal(ScheduleErrors.NotAvailable, result.Error);
    }

    [Fact]
    public void BookSlot_UnknownSlot_ReturnsSlotNotFound()
    {
        var schedule = TestData.MondayMorningSchedule();

        var result = schedule.BookSlot(TimeSlotId.New(), TestData.PatientId, TestData.Fee, null, TestData.Now);

        Assert.Equal(ScheduleErrors.SlotNotFound, result.Error);
    }

    [Fact]
    public void ReleaseSlotOf_BookedAppointment_FreesTheSlot()
    {
        var schedule = TestData.MondayMorningSchedule();
        var slot = TestData.FirstFreeSlot(schedule);
        var appointment = schedule.BookSlot(slot.Id, TestData.PatientId, TestData.Fee, null, TestData.Now).Value;

        var result = schedule.ReleaseSlotOf(appointment.Id);

        Assert.True(result.IsSuccess);
        Assert.False(slot.IsBooked);
    }

    [Fact]
    public void EnsureCanBeRemoved_WithBookedFutureSlot_ReturnsHasBookedSlots()
    {
        var schedule = TestData.MondayMorningSchedule();
        schedule.BookSlot(TestData.FirstFreeSlot(schedule).Id, TestData.PatientId, TestData.Fee, null, TestData.Now);

        var result = schedule.EnsureCanBeRemoved(TestData.Now);

        Assert.Equal(ScheduleErrors.HasBookedSlots, result.Error);
    }
}
