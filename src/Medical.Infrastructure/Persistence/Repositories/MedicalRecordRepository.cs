using Medical.Application.Abstractions.Persistence;
using Medical.Domain.MedicalRecords;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Repositories;

internal sealed class MedicalRecordRepository(MedicalDbContext db) : IMedicalRecordRepository
{
    public Task<MedicalRecord?> GetByIdAsync(MedicalRecordId id, CancellationToken cancellationToken) =>
        db.MedicalRecords.AsTracking().Include(record => record.LabResults)
            .SingleOrDefaultAsync(record => record.Id == id, cancellationToken);

    public void Add(MedicalRecord record) => db.MedicalRecords.Add(record);
}
