using Medical.Domain.Common;

namespace Medical.Domain.Appointments;

public static class AppointmentErrors
{
    public static readonly Error NotFound = Error.NotFound("appointments.not-found", "The appointment was not found.");

    public static readonly Error NotScheduled =
        Error.RuleViolation("appointments.not-scheduled", "Only a scheduled appointment can be changed.");

    public static readonly Error AlreadyStarted =
        Error.RuleViolation("appointments.already-started", "The appointment has already started.");

    public static readonly Error NotStarted =
        Error.RuleViolation("appointments.not-started", "The appointment cannot be completed before it starts.");

    public static readonly Error NotAssignedDoctor =
        Error.Forbidden("appointments.not-assigned-doctor", "Only the doctor of the appointment can complete it.");

    public static readonly Error Cancelled = Error.RuleViolation("appointments.cancelled", "The appointment is cancelled.");

    public static readonly Error SymptomsTooLong =
        Error.Validation("appointments.symptoms-too-long", $"The symptoms are limited to {Appointment.MaxSymptomsLength} characters.");

    public static readonly Error NotesTooLong =
        Error.Validation("appointments.notes-too-long", $"The notes are limited to {Appointment.MaxNotesLength} characters.");

    public static readonly Error CancellationReasonTooLong = Error.Validation(
        "appointments.cancellation-reason-too-long",
        $"The cancellation reason is limited to {Appointment.MaxCancellationReasonLength} characters.");
}
