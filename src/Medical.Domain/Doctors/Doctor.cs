using Medical.Domain.Common;

namespace Medical.Domain.Doctors;

public sealed class Doctor : AggregateRoot<DoctorId>
{
    public const int MaxFullNameLength = 100;
    public const int MaxSpecializationLength = 100;
    public const int MaxLicenseNumberLength = 50;
    public const int MaxDetailsLength = 1000;

    private Doctor(DoctorId id, UserId userId, Money consultationFee)
        : base(id)
    {
        UserId = userId;
        ConsultationFee = consultationFee;
        IsActive = true;
    }

    // For EF Core materialization.
    private Doctor()
        : base(default) => ConsultationFee = null!;

    public UserId UserId { get; private set; }

    public string FullName { get; private set; } = string.Empty;

    public string Specialization { get; private set; } = string.Empty;

    public string LicenseNumber { get; private set; } = string.Empty;

    public string? Education { get; private set; }

    public string? Experience { get; private set; }

    public Money ConsultationFee { get; private set; }

    public bool IsActive { get; private set; }

    public static Result<Doctor> Create(UserId userId, DoctorProfile profile, Money consultationFee)
    {
        var doctor = new Doctor(DoctorId.New(), userId, consultationFee);
        var updated = doctor.UpdateProfile(profile);
        return updated.IsSuccess ? doctor : updated.Error;
    }

    public Result UpdateProfile(DoctorProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var fullName = Text.Normalize(profile.FullName);
        var specialization = Text.Normalize(profile.Specialization);
        var licenseNumber = Text.Normalize(profile.LicenseNumber);
        var education = Text.Normalize(profile.Education);
        var experience = Text.Normalize(profile.Experience);

        if (fullName is null || Text.IsTooLong(fullName, MaxFullNameLength))
        {
            return DoctorErrors.FullNameRequired;
        }

        if (specialization is null || Text.IsTooLong(specialization, MaxSpecializationLength))
        {
            return DoctorErrors.SpecializationRequired;
        }

        if (licenseNumber is null || Text.IsTooLong(licenseNumber, MaxLicenseNumberLength))
        {
            return DoctorErrors.LicenseNumberRequired;
        }

        if (Text.IsTooLong(education, MaxDetailsLength) || Text.IsTooLong(experience, MaxDetailsLength))
        {
            return DoctorErrors.DetailsTooLong;
        }

        FullName = fullName;
        Specialization = specialization;
        LicenseNumber = licenseNumber;
        Education = education;
        Experience = experience;
        return Result.Success();
    }

    public void ChangeConsultationFee(Money fee) => ConsultationFee = fee ?? throw new ArgumentNullException(nameof(fee));

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
