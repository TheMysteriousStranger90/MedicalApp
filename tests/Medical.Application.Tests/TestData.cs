using Medical.Application.Common;
using Medical.Domain.Appointments;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;
using Medical.Domain.Schedules;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Medical.Application.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2030, 1, 7, 8, 0, 0, TimeSpan.Zero);

    public static ClinicCalendar Calendar(string timeZoneId = "UTC", DateTimeOffset? now = null) =>
        new(Options.Create(new ClinicOptions { TimeZoneId = timeZoneId }), new FakeTimeProvider(now ?? Now));

    /// <summary>An appointment booked through the domain, Monday 2030-01-07 09:00 UTC.</summary>
    public static Appointment BookedAppointment(DoctorId doctorId, PatientId patientId)
    {
        var hours = DailyTimeWindow.Create(new TimeOnly(9, 0), new TimeOnly(10, 0)).Value;
        var validity = ValidityPeriod.Create(DateOnly.FromDateTime(Now.UtcDateTime), null).Value;
        var schedule = Schedule.Create(doctorId, DayOfWeek.Monday, hours, 30, validity, null).Value;
        schedule.GenerateSlots(Now, DateOnly.FromDateTime(Now.UtcDateTime), TimeZoneInfo.Utc);
        var fee = Money.Create(50m, "USD").Value;
        return schedule.BookSlot(schedule.Slots.First().Id, patientId, fee, null, Now).Value;
    }
}
