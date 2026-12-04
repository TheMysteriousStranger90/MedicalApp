using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Features.Appointments;

public interface IAppointmentQueries
{
    Task<AppointmentDto?> GetAsync(AppointmentId id, AccessScope scope, CancellationToken cancellationToken);

    /// <summary>Appointments in <paramref name="scope"/>, ordered by start time.</summary>
    Task<Result<Page<AppointmentDto>>> ListAsync(AppointmentFilter filter, AccessScope scope, PageRequest page, CancellationToken cancellationToken);
}
