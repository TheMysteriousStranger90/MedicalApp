using Medical.Application.Abstractions.Messaging;

namespace Medical.Application.Features.Appointments.GetAppointment;

public sealed record GetAppointmentQuery(Guid AppointmentId) : IQuery<AppointmentDto>;
