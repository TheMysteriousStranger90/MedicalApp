using Medical.Domain.Appointments;
using Medical.Domain.Common;
using Medical.Domain.Doctors;
using Medical.Domain.Patients;

namespace Medical.Domain.MedicalRecords;

/// <summary>A doctor's findings for a patient, optionally from a completed appointment, with lab results.</summary>
public sealed class MedicalRecord : AggregateRoot<MedicalRecordId>
{
    public const int MaxClinicalTextLength = 4000;
    public const int MaxLabFieldLength = 500;

    private readonly List<LabResult> labResults = [];

    private MedicalRecord(MedicalRecordId id, PatientId patientId, DoctorId doctorId, AppointmentId? appointmentId, DateTimeOffset createdAt)
        : base(id)
    {
        PatientId = patientId;
        DoctorId = doctorId;
        AppointmentId = appointmentId;
        CreatedAt = createdAt;
    }

    // For EF Core materialization.
    private MedicalRecord()
        : base(default)
    {
    }

    public PatientId PatientId { get; private set; }

    /// <summary>The doctor who wrote the record.</summary>
    public DoctorId DoctorId { get; private set; }

    public AppointmentId? AppointmentId { get; private set; }

    public string Diagnosis { get; private set; } = string.Empty;

    public string Treatment { get; private set; } = string.Empty;

    public string? Prescriptions { get; private set; }

    public string? Notes { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<LabResult> LabResults => labResults;

    public static Result<MedicalRecord> Create(PatientId patientId, DoctorId author, ClinicalFindings findings, DateTimeOffset now) =>
        Create(patientId, author, null, findings, now);

    public Result<LabResult> AddLabResult(LabResultDetails details, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(details);

        var testName = Text.Normalize(details.TestName);
        var testResult = Text.Normalize(details.TestResult);
        var referenceRange = Text.Normalize(details.ReferenceRange) ?? string.Empty;
        var labName = Text.Normalize(details.LabName);
        var comments = Text.Normalize(details.Comments);

        if (testName is null || Text.IsTooLong(testName, MaxLabFieldLength))
        {
            return MedicalRecordErrors.LabTestNameRequired;
        }

        if (testResult is null || Text.IsTooLong(testResult, MaxLabFieldLength))
        {
            return MedicalRecordErrors.LabResultRequired;
        }

        if (Text.IsTooLong(referenceRange, MaxLabFieldLength)
            || Text.IsTooLong(labName, MaxLabFieldLength)
            || Text.IsTooLong(comments, MaxLabFieldLength))
        {
            return MedicalRecordErrors.LabFieldTooLong;
        }

        if (details.TestDate > today)
        {
            return MedicalRecordErrors.LabTestDateInFuture;
        }

        var labResult = LabResult.Create(testName, testResult, referenceRange, details.TestDate, details.IsAbnormal, labName, comments);
        labResults.Add(labResult);
        return labResult;
    }

    internal static Result<MedicalRecord> CreateForAppointment(
        PatientId patientId,
        DoctorId author,
        AppointmentId appointmentId,
        ClinicalFindings findings,
        DateTimeOffset now) =>
        Create(patientId, author, appointmentId, findings, now);

    private static Result<MedicalRecord> Create(
        PatientId patientId,
        DoctorId author,
        AppointmentId? appointmentId,
        ClinicalFindings findings,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(findings);

        var diagnosis = Text.Normalize(findings.Diagnosis);
        var treatment = Text.Normalize(findings.Treatment);
        var prescriptions = Text.Normalize(findings.Prescriptions);
        var notes = Text.Normalize(findings.Notes);

        if (diagnosis is null || Text.IsTooLong(diagnosis, MaxClinicalTextLength))
        {
            return MedicalRecordErrors.DiagnosisRequired;
        }

        if (treatment is null || Text.IsTooLong(treatment, MaxClinicalTextLength))
        {
            return MedicalRecordErrors.TreatmentRequired;
        }

        if (Text.IsTooLong(prescriptions, MaxClinicalTextLength) || Text.IsTooLong(notes, MaxClinicalTextLength))
        {
            return MedicalRecordErrors.TextTooLong;
        }

        return new MedicalRecord(MedicalRecordId.New(), patientId, author, appointmentId, now)
        {
            Diagnosis = diagnosis,
            Treatment = treatment,
            Prescriptions = prescriptions,
            Notes = notes
        };
    }
}
