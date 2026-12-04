using Grpc.Core;
using Medical.Contracts.V1;
using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Auth;

public sealed class LockoutTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task Login_AfterFiveWrongPasswords_RejectsEvenTheRightPassword()
    {
        var email = $"lockout-{Guid.NewGuid():N}@tests.example";
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());
        var ct = TestContext.Current.CancellationToken;
        await client.RegisterPatientAsync(
            new RegisterPatientRequest
            {
                Email = email,
                Password = "Patient123!",
                FullName = "Locked Out",
                DateOfBirth = new Date { Year = 1990, Month = 1, Day = 1 },
                Gender = Gender.Female,
                Phone = "555-0103",
                Address = "4 Test Street"
            },
            cancellationToken: ct);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Assert.ThrowsAsync<RpcException>(() =>
                client.LoginAsync(new LoginRequest { Email = email, Password = "Wrong123!" }, cancellationToken: ct).ResponseAsync);
        }

        await RpcAssert.FailsWithAsync(
            () => client.LoginAsync(new LoginRequest { Email = email, Password = "Patient123!" }, cancellationToken: ct).ResponseAsync,
            StatusCode.Unauthenticated,
            "auth.invalid-credentials");
    }
}
