using Medical.Domain.Doctors;

namespace Medical.Application.Abstractions.Persistence;

public interface IDoctorRepository
{
    Task<Doctor?> GetByIdAsync(DoctorId id, CancellationToken cancellationToken);

    void Add(Doctor doctor);
}
