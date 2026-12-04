using Medical.Domain.Common;
using Medical.Domain.Patients;

namespace Medical.Domain.Tests.Patients;

public sealed class PatientTests
{
    private static readonly PatientDetails Details =
        new("  Alice Brown ", new DateOnly(1990, 5, 15), Gender.Female, "123-456-7890", "123 Main St");

    [Fact]
    public void Register_ValidDetails_NormalizesWhitespace()
    {
        var patient = Patient.Register(new UserId(Guid.NewGuid()), Details, TestData.Today).Value;

        Assert.Equal("Alice Brown", patient.FullName);
        Assert.Null(patient.Allergies);
    }

    [Fact]
    public void Register_DateOfBirthInFuture_ReturnsInvalidDateOfBirth()
    {
        var result = Patient.Register(new UserId(Guid.NewGuid()), Details with { DateOfBirth = TestData.Today.AddDays(1) }, TestData.Today);

        Assert.Equal(PatientErrors.InvalidDateOfBirth, result.Error);
    }

    [Fact]
    public void Register_UndefinedGender_ReturnsInvalidGender()
    {
        var result = Patient.Register(new UserId(Guid.NewGuid()), Details with { Gender = (Gender)42 }, TestData.Today);

        Assert.Equal(PatientErrors.InvalidGender, result.Error);
    }
}
