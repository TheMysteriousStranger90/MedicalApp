using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Domain.Appointments;

public sealed record AppointmentBooked(
    AppointmentId AppointmentId,
    DoctorId DoctorId,
    PatientId PatientId,
    DateTimeOffset StartsAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
