using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;

namespace Medical.Domain.Appointments;

public sealed record AppointmentCompleted(
    AppointmentId AppointmentId,
    DoctorId DoctorId,
    PatientId PatientId,
    MedicalRecordId MedicalRecordId,
    DateTimeOffset OccurredAt) : IDomainEvent;
