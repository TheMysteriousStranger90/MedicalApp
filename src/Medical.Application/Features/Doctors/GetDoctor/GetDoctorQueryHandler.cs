using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Common;
using Medical.Domain.Doctors;

namespace Medical.Application.Features.Doctors.GetDoctor;

internal sealed class GetDoctorQueryHandler(IDoctorQueries doctors) : IQueryHandler<GetDoctorQuery, DoctorDto>
{
    public async Task<Result<DoctorDto>> Handle(GetDoctorQuery query, CancellationToken cancellationToken)
    {
        var doctor = await doctors.GetAsync(new DoctorId(query.DoctorId), cancellationToken);
        return doctor is null ? DoctorErrors.NotFound : doctor;
    }
}
