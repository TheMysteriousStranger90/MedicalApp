using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;

namespace Medical.Application.Features.MedicalRecords;

public interface IMedicalRecordQueries
{
    Task<MedicalRecordDto?> GetAsync(MedicalRecordId id, AccessScope scope, CancellationToken cancellationToken);

    /// <summary>Records of the patient visible in <paramref name="scope"/>, newest first.</summary>
    Task<Result<Page<MedicalRecordDto>>> ListByPatientAsync(
        PatientId patientId, AccessScope scope, PageRequest page, CancellationToken cancellationToken);
}
