using Medical.GrpcService.IntegrationTests.Infrastructure;

namespace Medical.GrpcService.IntegrationTests.Authentication;

public sealed class LoginTests(MedicalApiFactory factory)
{
    private readonly AuthenticationService.AuthenticationServiceClient client = new(factory.CreateGrpcChannel());

    [Fact]
    public async Task Login_SeededDoctor_ReturnsTokenWithDoctorRole()
    {
        var request = new LoginRequest
        {
            Email = SeedAccounts.Cardiologist.Email,
            Password = SeedAccounts.Cardiologist.Password
        };

        var response = await client.LoginAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrEmpty(response.Token));
        Assert.Contains("Doctor", response.Roles);
        Assert.False(string.IsNullOrEmpty(response.UserId));
    }
}
