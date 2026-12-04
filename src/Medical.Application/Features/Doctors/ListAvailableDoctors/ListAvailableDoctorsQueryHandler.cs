using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Features.Doctors.ListAvailableDoctors;

internal sealed class ListAvailableDoctorsQueryHandler(IDoctorQueries doctors, ClinicCalendar calendar)
    : IQueryHandler<ListAvailableDoctorsQuery, IReadOnlyList<DoctorDto>>
{
    public async Task<Result<IReadOnlyList<DoctorDto>>> Handle(ListAvailableDoctorsQuery query, CancellationToken cancellationToken)
    {
        var (start, end) = calendar.ToUtcRange(query.Date, query.Date);
        var available = await doctors.ListWithFreeSlotsAsync(start, end, calendar.Now, query.Specialization, cancellationToken);
        return Result.Success(available);
    }
}
