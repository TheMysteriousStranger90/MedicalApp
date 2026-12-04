using MediatR;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Domain.Appointments;
using Microsoft.Extensions.Logging;

namespace Medical.Application.Features.Appointments.CancelAppointment;

/// <summary>Frees the time slot of a cancelled appointment so that it can be booked again.</summary>
internal sealed partial class ReleaseSlotWhenAppointmentCancelled(
    IScheduleRepository schedules,
    ILogger<ReleaseSlotWhenAppointmentCancelled> logger) : INotificationHandler<DomainEventNotification<AppointmentCancelled>>
{
    public async Task Handle(DomainEventNotification<AppointmentCancelled> notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);
        var appointmentId = notification.DomainEvent.AppointmentId;

        var schedule = await schedules.GetByAppointmentIdAsync(appointmentId, cancellationToken);
        if (schedule is null || schedule.ReleaseSlotOf(appointmentId).IsFailure)
        {
            LogNoSlot(logger, appointmentId.Value);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No booked time slot found for cancelled appointment {AppointmentId}")]
    private static partial void LogNoSlot(ILogger logger, Guid appointmentId);
}
