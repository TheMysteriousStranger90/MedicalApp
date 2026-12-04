using Medical.Application.Abstractions.Authentication;
using Medical.Application.Common;
using Medical.Application.Features.Patients;
using Medical.Domain.Common;
using Medical.Domain.Patients;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Queries;

internal sealed class PatientQueries(MedicalDbContext db) : IPatientQueries
{
    public async Task<PatientDto?> GetAsync(PatientId id, AccessScope scope, CancellationToken cancellationToken)
    {
        var patient = await db.VisiblePatients(scope).SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);
        return patient is null ? null : ToDto(patient);
    }

    public async Task<Result<Page<PatientDto>>> ListAsync(AccessScope scope, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = await db.VisiblePatients(scope)
            .OrderBy(patient => patient.FullName)
            .ThenBy(patient => patient.Id)
            .ToPageAsync(page, cancellationToken);
        return rows.Map(ToDto);
    }

    public Task<bool> IsVisibleAsync(PatientId id, AccessScope scope, CancellationToken cancellationToken) =>
        db.VisiblePatients(scope).AnyAsync(patient => patient.Id == id, cancellationToken);

    public async Task<PatientId?> FindIdByUserIdAsync(UserId userId, CancellationToken cancellationToken) =>
        await db.Patients.Where(patient => patient.UserId == userId).Select(patient => (PatientId?)patient.Id).SingleOrDefaultAsync(cancellationToken);

    private static PatientDto ToDto(Patient patient) => new(
        patient.Id.Value,
        patient.FullName,
        patient.DateOfBirth,
        patient.Gender,
        patient.Phone,
        patient.Address,
        patient.EmergencyContact,
        patient.BloodGroup,
        patient.Allergies,
        patient.ChronicConditions);
}
