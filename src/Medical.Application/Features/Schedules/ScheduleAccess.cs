using Medical.Application.Abstractions.Authentication;
using Medical.Domain.Doctors;

namespace Medical.Application.Features.Schedules;

internal static class ScheduleAccess
{
    /// <summary>Doctors manage their own schedules; administrators manage all of them.</summary>
    public static bool CanManage(this ICurrentUser user, DoctorId owner) =>
        user.IsInRole(Roles.Administrator) || user.DoctorId == owner;
}
