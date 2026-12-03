using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Doctors;

public sealed class GetDoctorsTests(MedicalApiFactory factory)
{
    private readonly DoctorService.DoctorServiceClient client = new(factory.CreateGrpcChannel());

    [Fact]
    public async Task GetDoctors_BySpecialization_ReturnsOnlyMatchingDoctors()
    {
        var request = new GetDoctorsRequest { Specialization = "Cardiology" };

        var response = await client.GetDoctorsAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotEmpty(response.Doctors);
        Assert.All(response.Doctors, doctor => Assert.Equal("Cardiology", doctor.Specialization));
    }
}
