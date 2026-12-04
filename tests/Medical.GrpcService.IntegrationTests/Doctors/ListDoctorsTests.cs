using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Doctors;

public sealed class ListDoctorsTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task ListDoctors_Anonymous_ReturnsUnauthenticated()
    {
        var client = new DoctorService.DoctorServiceClient(factory.CreateInvoker());

        await RpcAssert.FailsWithAsync(
            () => client.ListDoctorsAsync(new ListDoctorsRequest(), cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.Unauthenticated);
    }

    [Fact]
    public async Task ListDoctors_BySpecialization_ReturnsOnlyMatchingDoctorsWithFees()
    {
        var patient = await factory.RegisterPatientAsync();
        var client = new DoctorService.DoctorServiceClient(factory.CreateInvoker(patient.Token));

        var response = await client.ListDoctorsAsync(
            new ListDoctorsRequest { Specialization = "Cardiology" },
            cancellationToken: TestContext.Current.CancellationToken);

        var doctor = Assert.Single(response.Doctors);
        Assert.Equal("Cardiology", doctor.Specialization);
        Assert.Equal(150, doctor.ConsultationFee.Units);
        Assert.Equal("USD", doctor.ConsultationFee.CurrencyCode);
    }

    [Fact]
    public async Task ListDoctors_SmallPageSize_ReturnsTokenForTheNextPage()
    {
        var patient = await factory.RegisterPatientAsync();
        var client = new DoctorService.DoctorServiceClient(factory.CreateInvoker(patient.Token));
        var ct = TestContext.Current.CancellationToken;

        var first = await client.ListDoctorsAsync(new ListDoctorsRequest { PageSize = 4 }, cancellationToken: ct);
        var second = await client.ListDoctorsAsync(new ListDoctorsRequest { PageSize = 4, PageToken = first.NextPageToken }, cancellationToken: ct);

        Assert.Equal(4, first.Doctors.Count);
        Assert.NotEmpty(first.NextPageToken);
        Assert.Empty(first.Doctors.Select(d => d.DoctorId).Intersect(second.Doctors.Select(d => d.DoctorId)));
    }
}
