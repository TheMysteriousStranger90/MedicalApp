using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Appointments.UpdateAppointment;

/// <summary>The patient changes the symptoms, the doctor the notes; null leaves a value unchanged, empty clears it.</summary>
public sealed record UpdateAppointmentCommand(Guid AppointmentId, string? Symptoms, string? Notes) : ICommand<AppointmentDto>;
