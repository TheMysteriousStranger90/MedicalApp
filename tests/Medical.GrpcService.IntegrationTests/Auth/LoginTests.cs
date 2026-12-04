using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.Infrastructure.Persistence.Seeding;

namespace Medical.GrpcService.IntegrationTests.Auth;

public sealed class LoginTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task Login_SeededDoctor_ReturnsTokenWithDoctorRoleAndDoctorId()
    {
        var token = await factory.SignInDoctorAsync();

        Assert.False(string.IsNullOrEmpty(token.Token));
        Assert.Contains("Doctor", token.Roles);
        Assert.True(Guid.TryParse(token.DoctorId, out _));
        Assert.Empty(token.PatientId);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthenticatedWithoutRevealingTheAccount()
    {
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());

        await RpcAssert.FailsWithAsync(
            () => client.LoginAsync(
                new LoginRequest { Email = DemoDataSeeder.DoctorEmail(1), Password = "Wrong123!" },
                cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.Unauthenticated,
            "auth.invalid-credentials");
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsTheSameErrorAsWrongPassword()
    {
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());

        await RpcAssert.FailsWithAsync(
            () => client.LoginAsync(
                new LoginRequest { Email = "nobody@tests.example", Password = "Whatever123!" },
                cancellationToken: TestContext.Current.CancellationToken).ResponseAsync,
            StatusCode.Unauthenticated,
            "auth.invalid-credentials");
    }
}
