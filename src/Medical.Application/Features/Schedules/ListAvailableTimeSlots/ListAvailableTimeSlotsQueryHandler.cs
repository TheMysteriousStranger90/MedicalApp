using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Doctors;

namespace Medical.Application.Features.Schedules.ListAvailableTimeSlots;

internal sealed class ListAvailableTimeSlotsQueryHandler(IScheduleQueries schedules, ClinicCalendar calendar)
    : IQueryHandler<ListAvailableTimeSlotsQuery, IReadOnlyList<TimeSlotDto>>
{
    public async Task<Result<IReadOnlyList<TimeSlotDto>>> Handle(ListAvailableTimeSlotsQuery query, CancellationToken cancellationToken)
    {
        var (start, end) = calendar.ToUtcRange(query.From, query.To);
        var slots = await schedules.ListFreeSlotsAsync(new DoctorId(query.DoctorId), start, end, calendar.Now, cancellationToken);
        return Result.Success(slots);
    }
}
