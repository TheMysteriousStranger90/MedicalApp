using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Domain.Appointments;

public sealed record AppointmentCancelled(
    AppointmentId AppointmentId,
    DoctorId DoctorId,
    PatientId PatientId,
    CancellationInitiator CancelledBy,
    DateTimeOffset OccurredAt) : IDomainEvent;
