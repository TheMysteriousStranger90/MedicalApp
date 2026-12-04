using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Features.Appointments.ListAppointments;

internal sealed class ListAppointmentsQueryHandler(IAppointmentQueries appointments, ICurrentUser currentUser)
    : IQueryHandler<ListAppointmentsQuery, Page<AppointmentDto>>
{
    public Task<Result<Page<AppointmentDto>>> Handle(ListAppointmentsQuery query, CancellationToken cancellationToken) =>
        appointments.ListAsync(query.Filter, AccessScope.For(currentUser), query.Page, cancellationToken);
}
