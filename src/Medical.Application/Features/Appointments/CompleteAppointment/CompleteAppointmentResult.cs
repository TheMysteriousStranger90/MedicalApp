namespace Medical.Application.Features.Appointments.CompleteAppointment;

public sealed record CompleteAppointmentResult(AppointmentDto Appointment, Guid MedicalRecordId);
