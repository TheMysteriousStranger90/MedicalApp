using Medical.Domain.Common;

namespace Medical.Domain.Schedules;

public static class ScheduleErrors
{
    public static readonly Error NotFound = Error.NotFound("schedules.not-found", "The schedule was not found.");

    public static readonly Error InvalidSlotDuration = Error.Validation(
        "schedules.invalid-slot-duration",
        $"The slot duration must be between {Schedule.MinSlotDurationMinutes} and {Schedule.MaxSlotDurationMinutes} minutes and fit into the working hours.");

    public static readonly Error InvalidDayOfWeek = Error.Validation("schedules.invalid-day-of-week", "The day of the week is not valid.");

    public static readonly Error NotesTooLong =
        Error.Validation("schedules.notes-too-long", $"The notes are limited to {Schedule.MaxNotesLength} characters.");

    public static readonly Error Overlapping =
        Error.Conflict("schedules.overlapping", "The doctor already has a schedule for overlapping hours on this day.");

    public static readonly Error NotAvailable =
        Error.RuleViolation("schedules.not-available", "The schedule does not accept bookings at the moment.");

    public static readonly Error SlotNotFound = Error.NotFound("schedules.slot-not-found", "The time slot was not found.");

    public static readonly Error SlotInPast = Error.RuleViolation("schedules.slot-in-past", "The time slot has already started.");

    public static readonly Error SlotAlreadyBooked =
        Error.Conflict("schedules.slot-already-booked", "The time slot is already booked.");

    public static readonly Error BookedSlotsOutsideNewHours = Error.RuleViolation(
        "schedules.booked-slots-outside-new-hours",
        "Some booked future slots would fall outside the new hours. Cancel or move those appointments first.");

    public static readonly Error HasBookedSlots =
        Error.RuleViolation("schedules.has-booked-slots", "The schedule has booked future slots and cannot be removed.");

    public static readonly Error NoSlotForAppointment =
        Error.NotFound("schedules.no-slot-for-appointment", "No time slot of this schedule is booked for the appointment.");
}
