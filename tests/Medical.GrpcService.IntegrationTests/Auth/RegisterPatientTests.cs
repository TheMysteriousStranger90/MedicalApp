using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Auth;

public sealed class RegisterPatientTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task RegisterPatient_NewEmail_ReturnsPatientToken()
    {
        var token = await factory.RegisterPatientAsync();

        Assert.Contains("Patient", token.Roles);
        Assert.True(Guid.TryParse(token.PatientId, out _));
    }

    [Fact]
    public async Task RegisterPatient_ExistingEmail_ReturnsAlreadyExists()
    {
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());
        var request = new RegisterPatientRequest
        {
            Email = $"twice-{Guid.NewGuid():N}@tests.example",
            Password = "Patient123!",
            FullName = "Twice Registered",
            DateOfBirth = new Date { Year = 1980, Month = 2, Day = 3 },
            Gender = Gender.Male,
            Phone = "555-0101",
            Address = "2 Test Street"
        };
        await client.RegisterPatientAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        await RpcAssert.FailsWithAsync(
            () => client.RegisterPatientAsync(request, cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.AlreadyExists,
            "auth.email-taken");
    }

    [Fact]
    public async Task RegisterPatient_MissingGender_ReturnsInvalidArgumentForTheField()
    {
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());
        var request = new RegisterPatientRequest
        {
            Email = $"nogender-{Guid.NewGuid():N}@tests.example",
            Password = "Patient123!",
            FullName = "No Gender",
            DateOfBirth = new Date { Year = 1980, Month = 2, Day = 3 },
            Phone = "555-0102",
            Address = "3 Test Street"
        };

        var status = await RpcAssert.FailsWithAsync(
            () => client.RegisterPatientAsync(request, cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.InvalidArgument,
            "validation-failed");

        var badRequest = status.GetDetail<Google.Rpc.BadRequest>();
        Assert.Contains(badRequest.FieldViolations, violation => violation.Field == "gender");
    }
}
