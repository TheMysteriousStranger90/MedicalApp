using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Common;
using Medical.Application.Features.Patients;
using Medical.Domain.Common;
using Medical.Domain.Patients;

namespace Medical.Application.Features.MedicalRecords.ListMedicalRecords;

internal sealed class ListMedicalRecordsQueryHandler(IMedicalRecordQueries records, IPatientQueries patients, ICurrentUser currentUser)
    : IQueryHandler<ListMedicalRecordsQuery, Page<MedicalRecordDto>>
{
    public async Task<Result<Page<MedicalRecordDto>>> Handle(ListMedicalRecordsQuery query, CancellationToken cancellationToken)
    {
        var scope = AccessScope.For(currentUser);
        var patientId = new PatientId(query.PatientId);
        if (!await patients.IsVisibleAsync(patientId, scope, cancellationToken))
        {
            return PatientErrors.NotFound;
        }

        return await records.ListByPatientAsync(patientId, scope, query.Page, cancellationToken);
    }
}
