using Medical.Application.Abstractions.Persistence;
using Medical.Domain.Doctors;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Repositories;

internal sealed class DoctorRepository(MedicalDbContext db) : IDoctorRepository
{
    public Task<Doctor?> GetByIdAsync(DoctorId id, CancellationToken cancellationToken) =>
        db.Doctors.AsTracking().SingleOrDefaultAsync(doctor => doctor.Id == id, cancellationToken);

    public void Add(Doctor doctor) => db.Doctors.Add(doctor);
}
