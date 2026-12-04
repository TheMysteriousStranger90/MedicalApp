using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;

namespace Medical.Application.Features.Appointments.ListAppointments;

public sealed record ListAppointmentsQuery(AppointmentFilter Filter, PageRequest Page) : IQuery<Page<AppointmentDto>>;
