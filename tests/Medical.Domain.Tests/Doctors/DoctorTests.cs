using Medical.Domain.Common;
using Medical.Domain.Doctors;

namespace Medical.Domain.Tests.Doctors;

public sealed class DoctorTests
{
    private static readonly DoctorProfile Profile = new("Dr. John Smith", "Cardiology", "LIC-001");

    [Fact]
    public void Create_ValidProfile_IsActive()
    {
        var doctor = Doctor.Create(new UserId(Guid.NewGuid()), Profile, TestData.Fee).Value;

        Assert.True(doctor.IsActive);
        Assert.Equal("Cardiology", doctor.Specialization);
    }

    [Fact]
    public void Create_WithoutLicenseNumber_ReturnsLicenseNumberRequired()
    {
        var result = Doctor.Create(new UserId(Guid.NewGuid()), Profile with { LicenseNumber = " " }, TestData.Fee);

        Assert.Equal(DoctorErrors.LicenseNumberRequired, result.Error);
    }
}
