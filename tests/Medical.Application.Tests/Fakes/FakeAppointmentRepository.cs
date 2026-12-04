using Medical.Application.Abstractions.Persistence;
using Medical.Domain.Appointments;

namespace Medical.Application.Tests.Fakes;

internal sealed class FakeAppointmentRepository(params Appointment[] appointments) : IAppointmentRepository
{
    private readonly List<Appointment> items = [.. appointments];

    public Task<Appointment?> GetByIdAsync(AppointmentId id, CancellationToken cancellationToken) =>
        Task.FromResult(items.Find(appointment => appointment.Id == id));

    public void Add(Appointment appointment) => items.Add(appointment);
}
