using Medical.Domain.Common;

namespace Medical.Domain.Patients;

public sealed class Patient : AggregateRoot<PatientId>
{
    public const int MaxFullNameLength = 100;
    public const int MaxPhoneLength = 30;
    public const int MaxAddressLength = 200;
    public const int MaxDetailsLength = 1000;

    private static readonly DateOnly EarliestDateOfBirth = new(1900, 1, 1);

    private Patient(PatientId id, UserId userId)
        : base(id) => UserId = userId;

    // For EF Core materialization.
    private Patient()
        : base(default)
    {
    }

    public UserId UserId { get; private set; }

    public string FullName { get; private set; } = string.Empty;

    public DateOnly DateOfBirth { get; private set; }

    public Gender Gender { get; private set; }

    public string Phone { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public string? EmergencyContact { get; private set; }

    public string? BloodGroup { get; private set; }

    public string? Allergies { get; private set; }

    public string? ChronicConditions { get; private set; }

    public static Result<Patient> Register(UserId userId, PatientDetails details, DateOnly today)
    {
        var patient = new Patient(PatientId.New(), userId);
        var updated = patient.UpdateDetails(details, today);
        return updated.IsSuccess ? patient : updated.Error;
    }

    public Result UpdateDetails(PatientDetails details, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(details);

        var fullName = Text.Normalize(details.FullName);
        var phone = Text.Normalize(details.Phone);
        var address = Text.Normalize(details.Address);
        string?[] medical =
        [
            Text.Normalize(details.EmergencyContact),
            Text.Normalize(details.BloodGroup),
            Text.Normalize(details.Allergies),
            Text.Normalize(details.ChronicConditions)
        ];

        if (fullName is null || Text.IsTooLong(fullName, MaxFullNameLength))
        {
            return PatientErrors.FullNameRequired;
        }

        if (details.DateOfBirth >= today || details.DateOfBirth < EarliestDateOfBirth)
        {
            return PatientErrors.InvalidDateOfBirth;
        }

        if (!Enum.IsDefined(details.Gender))
        {
            return PatientErrors.InvalidGender;
        }

        if (phone is null || Text.IsTooLong(phone, MaxPhoneLength))
        {
            return PatientErrors.PhoneRequired;
        }

        if (address is null || Text.IsTooLong(address, MaxAddressLength))
        {
            return PatientErrors.AddressRequired;
        }

        if (medical.Any(value => Text.IsTooLong(value, MaxDetailsLength)))
        {
            return PatientErrors.DetailsTooLong;
        }

        FullName = fullName;
        DateOfBirth = details.DateOfBirth;
        Gender = details.Gender;
        Phone = phone;
        Address = address;
        EmergencyContact = medical[0];
        BloodGroup = medical[1];
        Allergies = medical[2];
        ChronicConditions = medical[3];
        return Result.Success();
    }
}
