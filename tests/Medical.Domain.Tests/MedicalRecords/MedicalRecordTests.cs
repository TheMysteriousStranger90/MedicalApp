using Medical.Domain.MedicalRecords;

namespace Medical.Domain.Tests.MedicalRecords;

public sealed class MedicalRecordTests
{
    private static readonly ClinicalFindings Findings = new("Hypertension", "Low-salt diet");

    [Fact]
    public void Create_WithoutTreatment_ReturnsTreatmentRequired()
    {
        var result = MedicalRecord.Create(TestData.PatientId, TestData.DoctorId, Findings with { Treatment = "" }, TestData.Now);

        Assert.Equal(MedicalRecordErrors.TreatmentRequired, result.Error);
    }

    [Fact]
    public void Create_ManualRecord_HasNoAppointment()
    {
        var record = MedicalRecord.Create(TestData.PatientId, TestData.DoctorId, Findings, TestData.Now).Value;

        Assert.Null(record.AppointmentId);
        Assert.Equal(TestData.Now, record.CreatedAt);
    }

    [Fact]
    public void AddLabResult_ValidResult_AddsItToTheRecord()
    {
        var record = MedicalRecord.Create(TestData.PatientId, TestData.DoctorId, Findings, TestData.Now).Value;
        var details = new LabResultDetails("Blood pressure", "150/95", "<120/80", TestData.Today, IsAbnormal: true);

        var result = record.AddLabResult(details, TestData.Today);

        var labResult = Assert.Single(record.LabResults);
        Assert.Equal(result.Value, labResult);
        Assert.True(labResult.IsAbnormal);
    }

    [Fact]
    public void AddLabResult_TestDateInFuture_ReturnsError()
    {
        var record = MedicalRecord.Create(TestData.PatientId, TestData.DoctorId, Findings, TestData.Now).Value;
        var details = new LabResultDetails("Glucose", "5.1", "3.9-5.5", TestData.Today.AddDays(1), IsAbnormal: false);

        var result = record.AddLabResult(details, TestData.Today);

        Assert.Equal(MedicalRecordErrors.LabTestDateInFuture, result.Error);
        Assert.Empty(record.LabResults);
    }
}
