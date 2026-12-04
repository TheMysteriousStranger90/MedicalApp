using Medical.Domain.Appointments;
using Medical.Domain.Doctors;
using Medical.Domain.MedicalRecords;

namespace Medical.Domain.Tests.Appointments;

public sealed class AppointmentTests
{
    private static readonly ClinicalFindings Findings = new("Migraine", "Rest and hydration", "Ibuprofen 200 mg");

    [Fact]
    public void Cancel_BeforeStart_CancelsAndRaisesAppointmentCancelled()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Cancel("Feeling better", CancellationInitiator.Patient, TestData.Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(AppointmentStatus.Cancelled, appointment.Status);
        Assert.Equal("Feeling better", appointment.CancellationReason);
        Assert.Contains(appointment.DomainEvents, e => e is AppointmentCancelled cancelled && cancelled.AppointmentId == appointment.Id);
    }

    [Fact]
    public void Cancel_ByPatient_RecordsInitiatorAndRaisesEvent()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Cancel("reason", CancellationInitiator.Patient, TestData.Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(CancellationInitiator.Patient, appointment.CancelledBy);
        Assert.Equal(CancellationInitiator.Patient, appointment.DomainEvents.OfType<AppointmentCancelled>().Single().CancelledBy);
    }

    [Fact]
    public void Cancel_ByClinic_RecordsClinic()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Cancel("reason", CancellationInitiator.Clinic, TestData.Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(CancellationInitiator.Clinic, appointment.CancelledBy);
        Assert.Equal(CancellationInitiator.Clinic, appointment.DomainEvents.OfType<AppointmentCancelled>().Single().CancelledBy);
    }

    [Fact]
    public void Cancel_AfterStart_ReturnsAlreadyStarted()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Cancel(null, CancellationInitiator.Patient, appointment.Period.Start);

        Assert.Equal(AppointmentErrors.AlreadyStarted, result.Error);
    }

    [Fact]
    public void Cancel_AlreadyCancelled_ReturnsNotScheduled()
    {
        var appointment = BookFirstSlot();
        appointment.Cancel(null, CancellationInitiator.Patient, TestData.Now);

        var result = appointment.Cancel(null, CancellationInitiator.Patient, TestData.Now);

        Assert.Equal(AppointmentErrors.NotScheduled, result.Error);
    }

    [Fact]
    public void Complete_ByAssignedDoctorAfterStart_CreatesOneLinkedMedicalRecord()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Complete(TestData.DoctorId, Findings, appointment.Period.Start);

        var record = result.Value;
        Assert.Equal(AppointmentStatus.Completed, appointment.Status);
        Assert.Equal(record.Id, appointment.MedicalRecordId);
        Assert.Equal(appointment.Id, record.AppointmentId);
        Assert.Equal(appointment.PatientId, record.PatientId);
        Assert.Equal("Migraine", record.Diagnosis);
        Assert.Equal("Rest and hydration", record.Treatment);
        Assert.Contains(appointment.DomainEvents, e => e is AppointmentCompleted completed && completed.MedicalRecordId == record.Id);
    }

    [Fact]
    public void Complete_Twice_ReturnsNotScheduled()
    {
        var appointment = BookFirstSlot();
        appointment.Complete(TestData.DoctorId, Findings, appointment.Period.Start);

        var second = appointment.Complete(TestData.DoctorId, Findings, appointment.Period.Start);

        Assert.Equal(AppointmentErrors.NotScheduled, second.Error);
    }

    [Fact]
    public void Complete_ByAnotherDoctor_ReturnsNotAssignedDoctor()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Complete(DoctorId.New(), Findings, appointment.Period.Start);

        Assert.Equal(AppointmentErrors.NotAssignedDoctor, result.Error);
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
    }

    [Fact]
    public void Complete_BeforeStart_ReturnsNotStarted()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Complete(TestData.DoctorId, Findings, TestData.Now);

        Assert.Equal(AppointmentErrors.NotStarted, result.Error);
    }

    [Fact]
    public void Complete_WithoutDiagnosis_ReturnsDiagnosisRequiredAndStaysScheduled()
    {
        var appointment = BookFirstSlot();

        var result = appointment.Complete(TestData.DoctorId, Findings with { Diagnosis = "  " }, appointment.Period.Start);

        Assert.Equal(MedicalRecordErrors.DiagnosisRequired, result.Error);
        Assert.Equal(AppointmentStatus.Scheduled, appointment.Status);
        Assert.Null(appointment.MedicalRecordId);
    }

    [Fact]
    public void MarkPaid_CancelledAppointment_ReturnsCancelled()
    {
        var appointment = BookFirstSlot();
        appointment.Cancel(null, CancellationInitiator.Patient, TestData.Now);

        var result = appointment.MarkPaid();

        Assert.Equal(AppointmentErrors.Cancelled, result.Error);
        Assert.False(appointment.IsPaid);
    }

    [Fact]
    public void ChangeSymptoms_TooLong_ReturnsSymptomsTooLong()
    {
        var appointment = BookFirstSlot();

        var result = appointment.ChangeSymptoms(new string('x', Appointment.MaxSymptomsLength + 1));

        Assert.Equal(AppointmentErrors.SymptomsTooLong, result.Error);
    }

    private static Appointment BookFirstSlot()
    {
        var schedule = TestData.MondayMorningSchedule();
        return schedule.BookSlot(TestData.FirstFreeSlot(schedule).Id, TestData.PatientId, TestData.Fee, null, TestData.Now).Value;
    }
}
