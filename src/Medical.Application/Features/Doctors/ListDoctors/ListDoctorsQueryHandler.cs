using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Domain.Common;

namespace Medical.Application.Features.Doctors.ListDoctors;

internal sealed class ListDoctorsQueryHandler(IDoctorQueries doctors) : IQueryHandler<ListDoctorsQuery, Page<DoctorDto>>
{
    public Task<Result<Page<DoctorDto>>> Handle(ListDoctorsQuery query, CancellationToken cancellationToken) =>
        doctors.ListAsync(query.Specialization, query.Page, cancellationToken);
}
