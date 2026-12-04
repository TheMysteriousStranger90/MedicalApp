using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Domain.Common;
using Medical.Domain.Patients;

namespace Medical.Application.Features.Patients.GetPatient;

internal sealed class GetPatientQueryHandler(IPatientQueries patients, ICurrentUser currentUser) : IQueryHandler<GetPatientQuery, PatientDto>
{
    public async Task<Result<PatientDto>> Handle(GetPatientQuery query, CancellationToken cancellationToken)
    {
        var patient = await patients.GetAsync(new PatientId(query.PatientId), AccessScope.For(currentUser), cancellationToken);
        return patient is null ? PatientErrors.NotFound : patient;
    }
}
