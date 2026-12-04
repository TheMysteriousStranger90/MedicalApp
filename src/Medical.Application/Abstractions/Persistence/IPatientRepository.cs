using Medical.Domain.Patients;

namespace Medical.Application.Abstractions.Persistence;

public interface IPatientRepository
{
    Task<Patient?> GetByIdAsync(PatientId id, CancellationToken cancellationToken);

    void Add(Patient patient);
}
