using Medical.Domain.Appointments;

namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>
/// Reads for the outbox handlers of appointment e-mails. They run in the background without a calling user, so the read
/// is not scoped by <c>AccessScope</c>: the handler itself decides who the e-mail goes to.
/// </summary>
public interface INotificationQueries
{
    /// <summary>The appointment with the names of its doctor and patient, or null when it does not exist.</summary>
    Task<AppointmentNotificationData?> GetAppointmentAsync(AppointmentId id, CancellationToken cancellationToken);
}
