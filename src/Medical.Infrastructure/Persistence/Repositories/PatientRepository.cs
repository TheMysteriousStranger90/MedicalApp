using Medical.Application.Abstractions.Persistence;
using Medical.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Repositories;

internal sealed class PatientRepository(MedicalDbContext db) : IPatientRepository
{
    public Task<Patient?> GetByIdAsync(PatientId id, CancellationToken cancellationToken) =>
        db.Patients.AsTracking().SingleOrDefaultAsync(patient => patient.Id == id, cancellationToken);

    public void Add(Patient patient) => db.Patients.Add(patient);
}
