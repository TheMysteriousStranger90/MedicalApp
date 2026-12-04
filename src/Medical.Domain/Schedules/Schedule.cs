using Medical.Domain.Appointments;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Domain.Schedules;

/// <summary>
/// Weekly working hours of a doctor and the time slots generated from them.
/// The schedule guards slot booking, so a slot can never be booked twice.
/// </summary>
public sealed class Schedule : AggregateRoot<ScheduleId>
{
    public const int MinSlotDurationMinutes = 5;
    public const int MaxSlotDurationMinutes = 120;
    public const int MaxNotesLength = 500;

    private readonly List<TimeSlot> slots = [];

    private Schedule(ScheduleId id, DoctorId doctorId, DayOfWeek dayOfWeek, DailyTimeWindow hours, int slotDurationMinutes, ValidityPeriod validity)
        : base(id)
    {
        DoctorId = doctorId;
        DayOfWeek = dayOfWeek;
        Hours = hours;
        SlotDurationMinutes = slotDurationMinutes;
        Validity = validity;
        IsAvailable = true;
    }

    // For EF Core materialization.
    private Schedule()
        : base(default)
    {
        Hours = null!;
        Validity = null!;
    }

    public DoctorId DoctorId { get; private set; }

    public DayOfWeek DayOfWeek { get; private set; }

    /// <summary>Working hours in the clinic's time zone.</summary>
    public DailyTimeWindow Hours { get; private set; }

    public int SlotDurationMinutes { get; private set; }

    public ValidityPeriod Validity { get; private set; }

    public bool IsAvailable { get; private set; }

    public string? Notes { get; private set; }

    public IReadOnlyCollection<TimeSlot> Slots => slots;

    private TimeSpan SlotDuration => TimeSpan.FromMinutes(SlotDurationMinutes);

    public static Result<Schedule> Create(
        DoctorId doctorId,
        DayOfWeek dayOfWeek,
        DailyTimeWindow hours,
        int slotDurationMinutes,
        ValidityPeriod validity,
        string? notes)
    {
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(validity);

        var pattern = ValidatePattern(dayOfWeek, hours, slotDurationMinutes);
        if (pattern.IsFailure)
        {
            return pattern.Error;
        }

        var schedule = new Schedule(ScheduleId.New(), doctorId, dayOfWeek, hours, slotDurationMinutes, validity);
        var notesChanged = schedule.ChangeNotes(notes);
        return notesChanged.IsSuccess ? schedule : notesChanged.Error;
    }

    /// <summary>True when both schedules belong to the same doctor and share a weekday, hours and at least one date.</summary>
    public bool ConflictsWith(Schedule other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return other.Id != Id
            && other.DoctorId == DoctorId
            && other.DayOfWeek == DayOfWeek
            && other.Hours.Overlaps(Hours)
            && other.Validity.Overlaps(Validity);
    }

    /// <summary>
    /// Adds the missing free slots after <paramref name="now"/> up to and including <paramref name="until"/>.
    /// Wall-clock hours are converted with <paramref name="timeZone"/>; times skipped by a DST change get no slot.
    /// </summary>
    /// <returns>The number of slots added.</returns>
    public int GenerateSlots(DateTimeOffset now, DateOnly until, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        var first = today > Validity.From ? today : Validity.From;
        var last = Validity.To is { } to && to < until ? to : until;
        var added = 0;

        for (var date = first; date <= last; date = date.AddDays(1))
        {
            if (date.DayOfWeek != DayOfWeek)
            {
                continue;
            }

            for (var start = Hours.Start.ToTimeSpan(); start + SlotDuration <= Hours.End.ToTimeSpan(); start += SlotDuration)
            {
                var local = date.ToDateTime(TimeOnly.FromTimeSpan(start));
                if (timeZone.IsInvalidTime(local))
                {
                    continue;
                }

                var startUtc = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, timeZone));
                var range = TimeRange.Create(startUtc, startUtc + SlotDuration).Value;
                if (range.Start <= now || slots.Exists(slot => slot.Range.Overlaps(range)))
                {
                    continue;
                }

                slots.Add(TimeSlot.Create(range));
                added++;
            }
        }

        return added;
    }

    /// <summary>Books a free future slot for the patient and creates the appointment for it.</summary>
    public Result<Appointment> BookSlot(TimeSlotId slotId, PatientId patientId, Money fee, string? symptoms, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(fee);

        if (!IsAvailable)
        {
            return ScheduleErrors.NotAvailable;
        }

        var slot = slots.Find(s => s.Id == slotId);
        if (slot is null)
        {
            return ScheduleErrors.SlotNotFound;
        }

        if (slot.Range.Start <= now)
        {
            return ScheduleErrors.SlotInPast;
        }

        if (slot.IsBooked)
        {
            return ScheduleErrors.SlotAlreadyBooked;
        }

        var appointment = Appointment.Book(DoctorId, patientId, slot.Range, fee, symptoms, now);
        if (appointment.IsFailure)
        {
            return appointment.Error;
        }

        slot.Book(appointment.Value.Id);
        return appointment;
    }

    /// <summary>Frees the slot held by a cancelled appointment.</summary>
    public Result ReleaseSlotOf(AppointmentId appointmentId)
    {
        var slot = slots.Find(s => s.AppointmentId == appointmentId);
        if (slot is null)
        {
            return ScheduleErrors.NoSlotForAppointment;
        }

        slot.Release();
        return Result.Success();
    }

    /// <summary>
    /// Changes the weekly pattern. Booked future slots are kept and must fit the new pattern;
    /// free future slots are replaced by slots generated from the new pattern up to <paramref name="generateUntil"/>.
    /// </summary>
    public Result Reschedule(
        DayOfWeek dayOfWeek,
        DailyTimeWindow hours,
        int slotDurationMinutes,
        DateTimeOffset now,
        DateOnly generateUntil,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(hours);
        ArgumentNullException.ThrowIfNull(timeZone);

        var pattern = ValidatePattern(dayOfWeek, hours, slotDurationMinutes);
        if (pattern.IsFailure)
        {
            return pattern;
        }

        var bookedAhead = slots.Where(slot => slot.IsBooked && slot.Range.Start > now);
        if (bookedAhead.Any(slot => !Fits(slot.Range, dayOfWeek, hours, timeZone)))
        {
            return ScheduleErrors.BookedSlotsOutsideNewHours;
        }

        slots.RemoveAll(slot => !slot.IsBooked && slot.Range.Start > now);
        DayOfWeek = dayOfWeek;
        Hours = hours;
        SlotDurationMinutes = slotDurationMinutes;
        GenerateSlots(now, generateUntil, timeZone);
        return Result.Success();
    }

    public void ChangeAvailability(bool isAvailable) => IsAvailable = isAvailable;

    public Result ChangeNotes(string? notes)
    {
        var normalized = Text.Normalize(notes);
        if (Text.IsTooLong(normalized, MaxNotesLength))
        {
            return ScheduleErrors.NotesTooLong;
        }

        Notes = normalized;
        return Result.Success();
    }

    /// <summary>A schedule can be removed only while none of its future slots is booked.</summary>
    public Result EnsureCanBeRemoved(DateTimeOffset now) =>
        slots.Exists(slot => slot.IsBooked && slot.Range.Start > now) ? ScheduleErrors.HasBookedSlots : Result.Success();

    private static Result ValidatePattern(DayOfWeek dayOfWeek, DailyTimeWindow hours, int slotDurationMinutes)
    {
        if (!Enum.IsDefined(dayOfWeek))
        {
            return ScheduleErrors.InvalidDayOfWeek;
        }

        if (slotDurationMinutes is < MinSlotDurationMinutes or > MaxSlotDurationMinutes
            || TimeSpan.FromMinutes(slotDurationMinutes) > hours.Duration)
        {
            return ScheduleErrors.InvalidSlotDuration;
        }

        return Result.Success();
    }

    private static bool Fits(TimeRange range, DayOfWeek dayOfWeek, DailyTimeWindow hours, TimeZoneInfo timeZone)
    {
        var start = TimeZoneInfo.ConvertTime(range.Start, timeZone);
        var end = TimeZoneInfo.ConvertTime(range.End, timeZone);
        return start.DayOfWeek == dayOfWeek
            && start.Date == end.Date
            && hours.Contains(TimeOnly.FromDateTime(start.DateTime), TimeOnly.FromDateTime(end.DateTime));
    }
}
