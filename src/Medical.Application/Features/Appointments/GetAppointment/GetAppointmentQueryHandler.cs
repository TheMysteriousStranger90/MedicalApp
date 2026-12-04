using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Features.Appointments.GetAppointment;

internal sealed class GetAppointmentQueryHandler(IAppointmentQueries appointments, ICurrentUser currentUser)
    : IQueryHandler<GetAppointmentQuery, AppointmentDto>
{
    public Task<Result<AppointmentDto>> Handle(GetAppointmentQuery query, CancellationToken cancellationToken) =>
        appointments.LoadAsync(new AppointmentId(query.AppointmentId), currentUser, cancellationToken);
}
