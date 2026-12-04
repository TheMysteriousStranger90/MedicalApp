using System.Text.RegularExpressions;
using System.Web;
using Medical.Contracts.V1;
using Medical.Infrastructure.Persistence.Seeding;

namespace Medical.GrpcService.IntegrationTests.Infrastructure;

/// <summary>Signs in seeded accounts and registers fresh patients, so tests do not share mutable patient data.</summary>
internal static partial class TestAccounts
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

    public static Task<AccessToken> RegisterPatientAsync(this MedicalApiFactory factory) =>
        factory.RegisterPatientAsync(NewPatientEmail());

    /// <summary>A fresh address, so e-mails to it belong to the calling test only.</summary>
    public static string NewPatientEmail() => $"patient-{Guid.NewGuid():N}@tests.example";

    public static async Task<AccessToken> RegisterPatientAsync(this MedicalApiFactory factory, string email)
    {
        var client = new AuthService.AuthServiceClient(factory.CreateInvoker());
        var response = await client.RegisterPatientAsync(
            new RegisterPatientRequest
            {
                Email = email,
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

    /// <summary>
    /// Registers a patient with <paramref name="email"/> and confirms the address through the link of the confirmation
    /// e-mail (appointment e-mails go only to confirmed addresses). Runs the shared outbox to get that e-mail.
    /// </summary>
    public static async Task<AccessToken> RegisterConfirmedPatientAsync(this MedicalApiFactory factory, string email)
    {
        var registered = await factory.RegisterPatientAsync(email);
        var confirmation = (await factory.WaitForEmailsAsync(email))[0];
        var link = ConfirmationLinkPattern().Match(confirmation.TextBody);
        Assert.True(link.Success, "The confirmation e-mail has no confirmation link.");
        var query = HttpUtility.ParseQueryString(new Uri(link.Value).Query);

        await new AuthService.AuthServiceClient(factory.CreateInvoker()).ConfirmEmailAsync(
            new ConfirmEmailRequest { UserId = query["userId"], Token = query["token"] },
            cancellationToken: TestContext.Current.CancellationToken);
        return registered;
    }

    [GeneratedRegex(@"https?://\S+/Account/ConfirmEmail\?\S+")]
    private static partial Regex ConfirmationLinkPattern();
}
