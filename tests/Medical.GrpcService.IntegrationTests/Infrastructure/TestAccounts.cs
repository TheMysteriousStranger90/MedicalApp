using Medical.Contracts.V1;
using Medical.Infrastructure.Persistence.Seeding;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>Signs in seeded accounts and registers fresh patients, so tests do not share mutable patient data.</summary>
internal static class TestAccounts
{
    public static async Task<AccessToken> SignInDoctorAsync(this MedicalApiFactory factory, int number = 1) =>
        await factory.SignInAsync(DemoDataSeeder.DoctorEmail(number), DemoDataSeeder.DoctorPassword);

    public static async Task<AccessToken> SignInAdministratorAsync(this MedicalApiFactory factory) =>
        await factory.SignInAsync(DemoDataSeeder.AdministratorEmail, DemoDataSeeder.AdministratorPassword);

    public static async Task<AccessToken> SignInAsync(this MedicalApiFactory factory, string email, string password)
    {
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());
        var response = await client.LoginAsync(
            new LoginRequest { Email = email, Password = password },
            cancellationToken: TestContext.Current.CancellationToken);
        return response.AccessToken;
    }

    public static async Task<AccessToken> RegisterPatientAsync(this MedicalApiFactory factory)
    {
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());
        var response = await client.RegisterPatientAsync(
            new RegisterPatientRequest
            {
                Email = $"patient-{Guid.NewGuid():N}@tests.example",
                Password = "Patient123!",
                FullName = "Test Patient",
                DateOfBirth = new Date { Year = 1990, Month = 1, Day = 1 },
                Gender = Gender.Female,
                Phone = "555-0100",
                Address = "1 Test Street"
            },
            cancellationToken: TestContext.Current.CancellationToken);
        return response.AccessToken;
    }
}
