using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;
using Medical.Domain.Schedules;

namespace Medical.Domain.Tests;

/// <summary>Shared builders. Monday 2030-01-07 08:00 UTC is "now" unless a test says otherwise.</summary>
internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2030, 1, 7, 8, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    public static readonly DoctorId DoctorId = DoctorId.New();

    public static readonly PatientId PatientId = PatientId.New();

    public static Money Fee => Money.Create(50m, "USD").Value;

    public static DailyTimeWindow Hours(int fromHour, int toHour) =>
        DailyTimeWindow.Create(new TimeOnly(fromHour, 0), new TimeOnly(toHour, 0)).Value;

    public static ValidityPeriod OpenEndedFromToday => ValidityPeriod.Create(Today, null).Value;

    /// <summary>Mondays 09:00-12:00 UTC, 30-minute slots, generated for two weeks.</summary>
    public static Schedule MondayMorningSchedule(DateTimeOffset? now = null)
    {
        var schedule = Schedule.Create(DoctorId, DayOfWeek.Monday, Hours(9, 12), 30, OpenEndedFromToday, null).Value;
        schedule.GenerateSlots(now ?? Now, Today.AddDays(13), TimeZoneInfo.Utc);
        return schedule;
    }

    public static TimeSlot FirstFreeSlot(Schedule schedule) =>
        schedule.Slots.Where(slot => !slot.IsBooked).OrderBy(slot => slot.Range.Start).First();
}
