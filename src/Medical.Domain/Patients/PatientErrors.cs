using Medical.Domain.Common;

namespace Medical.Domain.Patients;

public static class PatientErrors
{
    public static readonly Error NotFound = Error.NotFound("patients.not-found", "The patient was not found.");

    public static readonly Error FullNameRequired =
        Error.Validation("patients.full-name-required", $"The full name is required, up to {Patient.MaxFullNameLength} characters.");

    public static readonly Error InvalidDateOfBirth =
        Error.Validation("patients.invalid-date-of-birth", "The date of birth must be in the past and after 1900-01-01.");

    public static readonly Error InvalidGender = Error.Validation("patients.invalid-gender", "The gender is not supported.");

    public static readonly Error PhoneRequired =
        Error.Validation("patients.phone-required", $"The phone is required, up to {Patient.MaxPhoneLength} characters.");

    public static readonly Error AddressRequired =
        Error.Validation("patients.address-required", $"The address is required, up to {Patient.MaxAddressLength} characters.");

    public static readonly Error DetailsTooLong =
        Error.Validation("patients.details-too-long", $"Medical details are limited to {Patient.MaxDetailsLength} characters each.");
}
