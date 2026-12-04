using Medical.Domain.MedicalRecords;

namespace Medical.Application.Abstractions.Persistence;

public interface IMedicalRecordRepository
{
    Task<MedicalRecord?> GetByIdAsync(MedicalRecordId id, CancellationToken cancellationToken);

    void Add(MedicalRecord record);
}
