using Medical.Domain.Common;

namespace Medical.Domain.MedicalRecords;

public static class MedicalRecordErrors
{
    public static readonly Error NotFound = Error.NotFound("medical-records.not-found", "The medical record was not found.");

    public static readonly Error DiagnosisRequired = Error.Validation(
        "medical-records.diagnosis-required", $"The diagnosis is required, up to {MedicalRecord.MaxClinicalTextLength} characters.");

    public static readonly Error TreatmentRequired = Error.Validation(
        "medical-records.treatment-required", $"The treatment is required, up to {MedicalRecord.MaxClinicalTextLength} characters.");

    public static readonly Error TextTooLong = Error.Validation(
        "medical-records.text-too-long", $"Prescriptions and notes are limited to {MedicalRecord.MaxClinicalTextLength} characters.");

    public static readonly Error LabTestNameRequired = Error.Validation(
        "medical-records.lab-test-name-required", $"The test name is required, up to {MedicalRecord.MaxLabFieldLength} characters.");

    public static readonly Error LabResultRequired = Error.Validation(
        "medical-records.lab-result-required", $"The test result is required, up to {MedicalRecord.MaxLabFieldLength} characters.");

    public static readonly Error LabFieldTooLong = Error.Validation(
        "medical-records.lab-field-too-long", $"Lab result fields are limited to {MedicalRecord.MaxLabFieldLength} characters.");

    public static readonly Error LabTestDateInFuture =
        Error.Validation("medical-records.lab-test-date-in-future", "The test date cannot be in the future.");
}
