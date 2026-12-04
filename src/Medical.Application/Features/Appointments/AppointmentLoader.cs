using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Appointments;
using Medical.Domain.Common;

namespace Medical.Application.Features.Appointments;

internal static class AppointmentLoader
{
    /// <summary>Re-reads the appointment as the caller sees it, with doctor and patient names.</summary>
    public static async Task<Result<AppointmentDto>> LoadAsync(
        this IAppointmentQueries queries, AppointmentId id, ICurrentUser user, CancellationToken cancellationToken)
    {
        var appointment = await queries.GetAsync(id, AccessScope.For(user), cancellationToken);
        return appointment is null ? AppointmentErrors.NotFound : appointment;
    }
}
