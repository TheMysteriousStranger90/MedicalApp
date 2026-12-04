using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.MedicalRecords;
using Medical.Domain.Patients;

namespace Medical.Domain.Appointments;

/// <summary>A visit of a patient to a doctor. Created only by booking a slot of a <see cref="Schedules.Schedule"/>.</summary>
public sealed class Appointment : AggregateRoot<AppointmentId>
{
    public const int MaxSymptomsLength = 1000;
    public const int MaxNotesLength = 2000;
    public const int MaxCancellationReasonLength = 500;

    private Appointment(AppointmentId id, DoctorId doctorId, PatientId patientId, TimeRange period, Money fee, DateTimeOffset createdAt)
        : base(id)
    {
        DoctorId = doctorId;
        PatientId = patientId;
        StartsAt = period.Start;
        EndsAt = period.End;
        Fee = fee;
        CreatedAt = createdAt;
        Status = AppointmentStatus.Scheduled;
    }

    // For EF Core materialization.
    private Appointment()
        : base(default) => Fee = null!;

    public DoctorId DoctorId { get; private set; }

    public PatientId PatientId { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public TimeRange Period => TimeRange.FromTrusted(StartsAt, EndsAt);

    public AppointmentStatus Status { get; private set; }

    public string? Symptoms { get; private set; }

    public string? Notes { get; private set; }

    /// <summary>The doctor's consultation fee at the time of booking.</summary>
    public Money Fee { get; private set; }

    public bool IsPaid { get; private set; }

    public string? CancellationReason { get; private set; }

    /// <summary>Who cancelled the appointment; null while it is not cancelled.</summary>
    public CancellationInitiator? CancelledBy { get; private set; }

    public MedicalRecordId? MedicalRecordId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Result ChangeSymptoms(string? symptoms)
    {
        if (Status != AppointmentStatus.Scheduled)
        {
            return AppointmentErrors.NotScheduled;
        }

        var normalized = Text.Normalize(symptoms);
        if (Text.IsTooLong(normalized, MaxSymptomsLength))
        {
            return AppointmentErrors.SymptomsTooLong;
        }

        Symptoms = normalized;
        return Result.Success();
    }

    public Result ChangeNotes(string? notes)
    {
        if (Status != AppointmentStatus.Scheduled)
        {
            return AppointmentErrors.NotScheduled;
        }

        var normalized = Text.Normalize(notes);
        if (Text.IsTooLong(normalized, MaxNotesLength))
        {
            return AppointmentErrors.NotesTooLong;
        }

        Notes = normalized;
        return Result.Success();
    }

    /// <summary>Cancels an appointment that has not started; <see cref="AppointmentCancelled"/> frees its slot.</summary>
    public Result Cancel(string? reason, CancellationInitiator cancelledBy, DateTimeOffset now)
    {
        if (Status != AppointmentStatus.Scheduled)
        {
            return AppointmentErrors.NotScheduled;
        }

        if (StartsAt <= now)
        {
            return AppointmentErrors.AlreadyStarted;
        }

        var normalized = Text.Normalize(reason);
        if (Text.IsTooLong(normalized, MaxCancellationReasonLength))
        {
            return AppointmentErrors.CancellationReasonTooLong;
        }

        Status = AppointmentStatus.Cancelled;
        CancellationReason = normalized;
        CancelledBy = cancelledBy;
        Raise(new AppointmentCancelled(Id, DoctorId, PatientId, cancelledBy, now));
        return Result.Success();
    }

    /// <summary>The assigned doctor completes the visit; the findings become the visit's medical record.</summary>
    public Result<MedicalRecord> Complete(DoctorId completedBy, ClinicalFindings findings, DateTimeOffset now)
    {
        if (Status != AppointmentStatus.Scheduled)
        {
            return AppointmentErrors.NotScheduled;
        }

        if (completedBy != DoctorId)
        {
            return AppointmentErrors.NotAssignedDoctor;
        }

        if (now < StartsAt)
        {
            return AppointmentErrors.NotStarted;
        }

        var record = MedicalRecord.CreateForAppointment(PatientId, DoctorId, Id, findings, now);
        if (record.IsFailure)
        {
            return record.Error;
        }

        Status = AppointmentStatus.Completed;
        MedicalRecordId = record.Value.Id;
        Raise(new AppointmentCompleted(Id, DoctorId, PatientId, record.Value.Id, now));
        return record;
    }

    /// <summary>Records the payment. Paying twice has no further effect.</summary>
    public Result MarkPaid()
    {
        if (Status == AppointmentStatus.Cancelled)
        {
            return AppointmentErrors.Cancelled;
        }

        IsPaid = true;
        return Result.Success();
    }

    internal static Result<Appointment> Book(
        DoctorId doctorId,
        PatientId patientId,
        TimeRange period,
        Money fee,
        string? symptoms,
        DateTimeOffset now)
    {
        var appointment = new Appointment(AppointmentId.New(), doctorId, patientId, period, fee, now);
        var symptomsChanged = appointment.ChangeSymptoms(symptoms);
        if (symptomsChanged.IsFailure)
        {
            return symptomsChanged.Error;
        }

        appointment.Raise(new AppointmentBooked(appointment.Id, doctorId, patientId, period.Start, now));
        return appointment;
    }
}
