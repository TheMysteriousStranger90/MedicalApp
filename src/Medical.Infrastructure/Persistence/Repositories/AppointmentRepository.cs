using Medical.Application.Abstractions.Persistence;
using Medical.Domain.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Medical.Infrastructure.Persistence.Repositories;

internal sealed class AppointmentRepository(MedicalDbContext db) : IAppointmentRepository
{
    public Task<Appointment?> GetByIdAsync(AppointmentId id, CancellationToken cancellationToken) =>
        db.Appointments.AsTracking().SingleOrDefaultAsync(appointment => appointment.Id == id, cancellationToken);

    public void Add(Appointment appointment) => db.Appointments.Add(appointment);
}
