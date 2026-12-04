using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Appointments.CancelAppointment;

public sealed record CancelAppointmentCommand(Guid AppointmentId, string? Reason) : ICommand<AppointmentDto>;
