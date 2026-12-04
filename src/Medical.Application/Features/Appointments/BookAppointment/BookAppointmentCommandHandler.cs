using Medical.Application.Abstractions.Authentication;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Common;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Schedules;

namespace Medical.Application.Features.Appointments.BookAppointment;

internal sealed class BookAppointmentCommandHandler(
    IScheduleRepository schedules,
    IDoctorRepository doctors,
    IAppointmentRepository appointments,
    IAppointmentQueries appointmentQueries,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    ClinicCalendar calendar) : ICommandHandler<BookAppointmentCommand, AppointmentDto>
{
    public async Task<Result<AppointmentDto>> Handle(BookAppointmentCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.PatientId is not { } patientId)
        {
            return ApplicationErrors.PermissionDenied;
        }

        var slotId = new TimeSlotId(command.TimeSlotId);
        var schedule = await schedules.GetBySlotIdAsync(slotId, cancellationToken);
        if (schedule is null)
        {
            return ScheduleErrors.SlotNotFound;
        }

        var doctor = await doctors.GetByIdAsync(schedule.DoctorId, cancellationToken);
        if (doctor is null || !doctor.IsActive)
        {
            return DoctorErrors.Inactive;
        }

        var booked = schedule.BookSlot(slotId, patientId, doctor.ConsultationFee, command.Symptoms, calendar.Now);
        if (booked.IsFailure)
        {
            return booked.Error;
        }

        appointments.Add(booked.Value);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsFailure)
        {
            // Another request booked the same slot between our read and our write.
            return saved.Error == ApplicationErrors.ConcurrencyConflict ? ScheduleErrors.SlotAlreadyBooked : saved.Error;
        }

        return await appointmentQueries.LoadAsync(booked.Value.Id, currentUser, cancellationToken);
    }
}
