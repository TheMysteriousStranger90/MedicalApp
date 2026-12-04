using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Appointments.BookAppointment;

/// <summary>The calling patient books a free slot; the fee is the doctor's current consultation fee.</summary>
[RequireRoles(Roles.Patient)]
public sealed record BookAppointmentCommand(Guid TimeSlotId, string? Symptoms) : ICommand<AppointmentDto>;
