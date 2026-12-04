using Google.Protobuf.WellKnownTypes;
using Medical.Application.Features.Appointments;
using Medical.Application.Features.Auth;
using Medical.Application.Features.Doctors;
using Medical.Application.Features.MedicalRecords;
using Medical.Application.Features.Patients;
using Medical.Application.Features.Schedules;
using Medical.Contracts.V1;
using DomainAppointmentStatus = Medical.Domain.Appointments.AppointmentStatus;
using DomainGender = Medical.Domain.Patients.Gender;

namespace Medical.GrpcService.Grpc;

/// <summary>Application DTOs to proto messages. Hand-written so every conversion is visible and checked by the compiler.</summary>
internal static class ContractMapping
{
    private const decimal NanosPerUnit = 1_000_000_000m;

    public static Money ToMoney(decimal amount, string currency)
    {
        var units = decimal.Truncate(amount);
        return new Money { CurrencyCode = currency, Units = (long)units, Nanos = (int)((amount - units) * NanosPerUnit) };
    }

    public static Date ToDate(this DateOnly date) => new() { Year = date.Year, Month = date.Month, Day = date.Day };

    public static TimeOfDay ToTimeOfDay(this TimeOnly time) => new() { Hours = time.Hour, Minutes = time.Minute };

    public static Weekday ToWeekday(this DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Monday => Weekday.Monday,
        DayOfWeek.Tuesday => Weekday.Tuesday,
        DayOfWeek.Wednesday => Weekday.Wednesday,
        DayOfWeek.Thursday => Weekday.Thursday,
        DayOfWeek.Friday => Weekday.Friday,
        DayOfWeek.Saturday => Weekday.Saturday,
        DayOfWeek.Sunday => Weekday.Sunday,
        _ => Weekday.Unspecified
    };

    public static AccessToken ToContract(this AuthenticationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var token = new AccessToken
        {
            Token = result.Token,
            ExpireTime = Timestamp.FromDateTimeOffset(result.ExpiresAt),
            UserId = result.UserId.ToString(),
            DoctorId = result.DoctorId?.ToString() ?? string.Empty,
            PatientId = result.PatientId?.ToString() ?? string.Empty,
            EmailVerified = result.EmailVerified
        };
        token.Roles.AddRange(result.Roles);
        return token;
    }

    public static Doctor ToContract(this DoctorDto doctor)
    {
        ArgumentNullException.ThrowIfNull(doctor);
        return new Doctor
        {
            DoctorId = doctor.Id.ToString(),
            FullName = doctor.FullName,
            Specialization = doctor.Specialization,
            LicenseNumber = doctor.LicenseNumber,
            Education = doctor.Education ?? string.Empty,
            Experience = doctor.Experience ?? string.Empty,
            ConsultationFee = ToMoney(doctor.ConsultationFee, doctor.Currency)
        };
    }

    public static Patient ToContract(this PatientDto patient)
    {
        ArgumentNullException.ThrowIfNull(patient);
        return new Patient
        {
            PatientId = patient.Id.ToString(),
            FullName = patient.FullName,
            DateOfBirth = patient.DateOfBirth.ToDate(),
            Gender = patient.Gender switch
            {
                DomainGender.Male => Gender.Male,
                DomainGender.Female => Gender.Female,
                _ => Gender.Unspecified
            },
            Phone = patient.Phone,
            Address = patient.Address,
            EmergencyContact = patient.EmergencyContact ?? string.Empty,
            BloodGroup = patient.BloodGroup ?? string.Empty,
            Allergies = patient.Allergies ?? string.Empty,
            ChronicConditions = patient.ChronicConditions ?? string.Empty
        };
    }

    public static Schedule ToContract(this ScheduleDto schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        return new Schedule
        {
            ScheduleId = schedule.Id.ToString(),
            DoctorId = schedule.DoctorId.ToString(),
            DayOfWeek = schedule.DayOfWeek.ToWeekday(),
            StartTime = schedule.StartTime.ToTimeOfDay(),
            EndTime = schedule.EndTime.ToTimeOfDay(),
            SlotDurationMinutes = schedule.SlotDurationMinutes,
            IsAvailable = schedule.IsAvailable,
            ValidFrom = schedule.ValidFrom.ToDate(),
            ValidTo = schedule.ValidTo?.ToDate(),
            Notes = schedule.Notes ?? string.Empty
        };
    }

    public static TimeSlot ToContract(this TimeSlotDto slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        return new TimeSlot
        {
            TimeSlotId = slot.Id.ToString(),
            ScheduleId = slot.ScheduleId.ToString(),
            StartTime = Timestamp.FromDateTimeOffset(slot.StartsAt),
            EndTime = Timestamp.FromDateTimeOffset(slot.EndsAt),
            IsBooked = slot.IsBooked
        };
    }

    public static Appointment ToContract(this AppointmentDto appointment)
    {
        ArgumentNullException.ThrowIfNull(appointment);
        return new Appointment
        {
            AppointmentId = appointment.Id.ToString(),
            DoctorId = appointment.DoctorId.ToString(),
            DoctorDisplayName = appointment.DoctorName,
            PatientId = appointment.PatientId.ToString(),
            PatientDisplayName = appointment.PatientName,
            StartTime = Timestamp.FromDateTimeOffset(appointment.StartsAt),
            EndTime = Timestamp.FromDateTimeOffset(appointment.EndsAt),
            Status = appointment.Status switch
            {
                DomainAppointmentStatus.Scheduled => AppointmentStatus.Scheduled,
                DomainAppointmentStatus.Completed => AppointmentStatus.Completed,
                DomainAppointmentStatus.Cancelled => AppointmentStatus.Cancelled,
                _ => AppointmentStatus.Unspecified
            },
            Symptoms = appointment.Symptoms ?? string.Empty,
            Notes = appointment.Notes ?? string.Empty,
            Fee = ToMoney(appointment.Fee, appointment.Currency),
            IsPaid = appointment.IsPaid,
            CancellationReason = appointment.CancellationReason ?? string.Empty,
            MedicalRecordId = appointment.MedicalRecordId?.ToString() ?? string.Empty,
            CreateTime = Timestamp.FromDateTimeOffset(appointment.CreatedAt)
        };
    }

    public static MedicalRecord ToContract(this MedicalRecordDto record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var contract = new MedicalRecord
        {
            MedicalRecordId = record.Id.ToString(),
            PatientId = record.PatientId.ToString(),
            DoctorId = record.DoctorId.ToString(),
            DoctorDisplayName = record.DoctorName,
            AppointmentId = record.AppointmentId?.ToString() ?? string.Empty,
            Diagnosis = record.Diagnosis,
            Treatment = record.Treatment,
            Prescriptions = record.Prescriptions ?? string.Empty,
            Notes = record.Notes ?? string.Empty,
            CreateTime = Timestamp.FromDateTimeOffset(record.CreatedAt)
        };
        contract.LabResults.AddRange(record.LabResults.Select(lab => new LabResult
        {
            LabResultId = lab.Id.ToString(),
            TestName = lab.TestName,
            Result = lab.TestResult,
            ReferenceRange = lab.ReferenceRange,
            TestDate = lab.TestDate.ToDate(),
            LabName = lab.LabName ?? string.Empty,
            IsAbnormal = lab.IsAbnormal,
            Comments = lab.Comments ?? string.Empty
        }));
        return contract;
    }
}
