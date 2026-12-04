using Medical.Application.Features.Notifications.Appointments;
using Medical.Domain.Appointments;

namespace Medical.Application.Tests.Fakes;

internal sealed class FakeNotificationQueries : INotificationQueries
{
    private readonly Dictionary<Guid, AppointmentNotificationData> appointments = [];

    public void Add(AppointmentNotificationData appointment) => appointments[appointment.AppointmentId] = appointment;

    public Task<AppointmentNotificationData?> GetAppointmentAsync(AppointmentId id, CancellationToken cancellationToken) =>
        Task.FromResult(appointments.GetValueOrDefault(id.Value));
}
