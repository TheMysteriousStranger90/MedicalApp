using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Appointments.MarkAppointmentPaid;

[RequireRoles(Roles.Doctor, Roles.Administrator)]
public sealed record MarkAppointmentPaidCommand(Guid AppointmentId) : ICommand<AppointmentDto>;
