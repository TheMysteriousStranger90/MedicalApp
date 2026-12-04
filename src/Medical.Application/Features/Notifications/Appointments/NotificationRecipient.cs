namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>Who an appointment e-mail goes to. One outbox message is one e-mail to one recipient.</summary>
public enum NotificationRecipient
{
    Patient = 1,
    Doctor = 2
}
