using Medical.Application.Abstractions.Persistence;
using Medical.Domain.MedicalRecords;

namespace Medical.Application.Tests.Fakes;

internal sealed class NoMedicalRecordRepository : IMedicalRecordRepository
{
    public List<MedicalRecord> Added { get; } = [];

    public Task<MedicalRecord?> GetByIdAsync(MedicalRecordId id, CancellationToken cancellationToken) =>
        Task.FromResult<MedicalRecord?>(null);

    public void Add(MedicalRecord record) => Added.Add(record);
}
