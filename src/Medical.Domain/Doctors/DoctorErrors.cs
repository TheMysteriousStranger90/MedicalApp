using Medical.Domain.Common;

namespace Medical.Domain.Doctors;

public static class DoctorErrors
{
    public static readonly Error NotFound = Error.NotFound("doctors.not-found", "The doctor was not found.");

    public static readonly Error FullNameRequired =
        Error.Validation("doctors.full-name-required", $"The full name is required, up to {Doctor.MaxFullNameLength} characters.");

    public static readonly Error SpecializationRequired =
        Error.Validation("doctors.specialization-required", $"The specialization is required, up to {Doctor.MaxSpecializationLength} characters.");

    public static readonly Error LicenseNumberRequired =
        Error.Validation("doctors.license-number-required", $"The license number is required, up to {Doctor.MaxLicenseNumberLength} characters.");

    public static readonly Error DetailsTooLong =
        Error.Validation("doctors.details-too-long", $"Education and experience are limited to {Doctor.MaxDetailsLength} characters.");

    public static readonly Error Inactive = Error.RuleViolation("doctors.inactive", "The doctor does not accept appointments.");
}
