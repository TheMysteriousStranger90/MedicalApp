using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Appointments.CompleteAppointment;

/// <summary>The doctor of the appointment records the findings; this creates the appointment's medical record.</summary>
[RequireRoles(Roles.Doctor)]
public sealed record CompleteAppointmentCommand(
    Guid AppointmentId,
    string Diagnosis,
    string Treatment,
    string? Prescriptions,
    string? Notes) : ICommand<CompleteAppointmentResult>;
