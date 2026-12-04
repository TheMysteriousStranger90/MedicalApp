namespace Medical.Application.Features.Notifications.Appointments;

/// <summary>How long before the appointment a reminder is due.</summary>
public enum ReminderLead
{
    /// <summary>24 hours before; superseded by <see cref="TwoHours"/> once less than two hours are left.</summary>
    Day = 1,

    /// <summary>2 hours before; outdated once the appointment has started.</summary>
    TwoHours = 2
}
