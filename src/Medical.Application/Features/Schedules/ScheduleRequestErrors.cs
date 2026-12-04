using Medical.Domain.Common;

namespace Medical.Application.Features.Schedules;

public static class ScheduleRequestErrors
{
    public static readonly Error DoctorRequired =
        Error.Validation("schedules.doctor-required", "An administrator must name the doctor the schedule is for.");
}
