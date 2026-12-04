using System.Net;
using System.Text.RegularExpressions;
using System.Web;
using Grpc.Core;
using Medical.Application.Abstractions.Identity;
using Medical.Application.Abstractions.Messaging;
using Medical.Application.Abstractions.Persistence;
using Medical.Application.Features.Notifications.EmailConfirmation;
using Medical.Contracts.V1;
using Medical.Domain.Common;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Medical.Infrastructure.Outbox;
using Medical.Infrastructure.Persistence;
using Medical.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Medical.GrpcService.IntegrationTests.Auth;

/// <summary>
/// E-mail confirmation end to end: registration queues the e-mail in the outbox, the outbox renders and sends it with
/// a link, the link confirms the address. Every test uses an address (or a seeded account) of its own, because the
/// outbox table and the recorder are shared by all tests (see <see cref="OutboxTestExtensions"/>).
/// </summary>
public sealed partial class EmailConfirmationTests(MedicalApiFactory factory)
{
    private const string PatientPassword = "Patient123!";
    private const string ConfirmationLinkStart = "https://localhost:7082/Account/ConfirmEmail?userId=";
    private const string InvalidConfirmationToken = "auth.invalid-confirmation-token";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RegisterPatient_EnqueuesConfirmationEmail_WithWorkingLink()
    {
        var email = TestAccounts.NewPatientEmail();
        var registered = await factory.RegisterPatientAsync(email);

        var sent = Assert.Single(await factory.WaitForEmailsAsync(email));
        var link = ConfirmationLink(sent.TextBody);
        Assert.StartsWith(ConfirmationLinkStart, link, StringComparison.Ordinal);
        Assert.Contains(WebUtility.HtmlEncode(link), sent.HtmlBody, StringComparison.Ordinal);
        var query = HttpUtility.ParseQueryString(new Uri(link).Query);
        Assert.Equal(registered.UserId, query["userId"]);

        await AuthClient().ConfirmEmailAsync(
            new ConfirmEmailRequest { UserId = query["userId"], Token = query["token"] }, cancellationToken: CancellationToken);

        var signedIn = await factory.SignInAsync(email, PatientPassword);
        Assert.True(signedIn.EmailVerified);
    }

    [Fact]
    public async Task RegisterPatient_Login_ReturnsEmailVerifiedFalse()
    {
        var email = TestAccounts.NewPatientEmail();
        var registered = await factory.RegisterPatientAsync(email);

        var signedIn = await factory.SignInAsync(email, PatientPassword);

        Assert.False(registered.EmailVerified);
        Assert.False(signedIn.EmailVerified);
    }

    [Fact]
    public async Task ConfirmEmail_WrongToken_ReturnsInvalidConfirmationToken()
    {
        var registered = await factory.RegisterPatientAsync();

        await RpcAssert.FailsWithAsync(
            () => AuthClient().ConfirmEmailAsync(
                new ConfirmEmailRequest { UserId = registered.UserId, Token = "d3Jvbmc" }, cancellationToken: CancellationToken).ResponseAsync,
            StatusCode.InvalidArgument,
            InvalidConfirmationToken);
    }

    [Fact]
    public async Task ConfirmEmail_UnknownUser_ReturnsSameError()
    {
        var registered = await factory.RegisterPatientAsync();
        var token = await GenerateTokenAsync(factory, Guid.Parse(registered.UserId));

        await RpcAssert.FailsWithAsync(
            () => AuthClient().ConfirmEmailAsync(
                new ConfirmEmailRequest { UserId = Guid.NewGuid().ToString(), Token = token }, cancellationToken: CancellationToken).ResponseAsync,
            StatusCode.InvalidArgument,
            InvalidConfirmationToken);
    }

    /// <summary>
    /// Replaces "token older than 24 hours is rejected": Identity's DataProtectorTokenProvider (10.0) reads
    /// DateTimeOffset.UtcNow directly instead of TimeProvider, so a fake clock cannot age a token. The provider
    /// enforces the configured lifespan itself; this pins that lifespan.
    /// </summary>
    [Fact]
    public void EmailConfirmationTokens_Configured_ExpireAfter24Hours()
    {
        var options = factory.Services.GetRequiredService<IOptions<DataProtectionTokenProviderOptions>>().Value;

        Assert.Equal(TimeSpan.FromHours(24), options.TokenLifespan);
    }

    [Fact]
    public async Task ConfirmEmail_TokenFromPreviousHost_StillValid()
    {
        var email = TestAccounts.NewPatientEmail();
        var registered = await factory.RegisterPatientAsync(email);
        var token = await GenerateTokenAsync(factory, Guid.Parse(registered.UserId));

        // A new host has its own key ring; it can only read the token with the keys stored in the database.
        await using var restarted = factory.WithWebHostBuilder(_ => { });
        await new AuthService.AuthServiceClient(MedicalApiFactory.CreateInvoker(restarted)).ConfirmEmailAsync(
            new ConfirmEmailRequest { UserId = registered.UserId, Token = token }, cancellationToken: CancellationToken);

        var signedIn = await factory.SignInAsync(email, PatientPassword);
        Assert.True(signedIn.EmailVerified);
        await using var scope = restarted.Services.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().DataProtectionKeys.AnyAsync(CancellationToken));
    }

    [Fact]
    public async Task ResendEmailConfirmation_Anonymous_ReturnsUnauthenticated()
    {
        await RpcAssert.FailsWithAsync(
            () => AuthClient().ResendEmailConfirmationAsync(
                new ResendEmailConfirmationRequest(), cancellationToken: CancellationToken).ResponseAsync,
            StatusCode.Unauthenticated,
            "unauthenticated");
    }

    [Fact]
    public async Task ResendEmailConfirmation_AlreadyConfirmed_SendsNothing()
    {
        // Seeded accounts have confirmed addresses. Other e-mails may reach doctor8 (appointments), so only confirmation links count.
        var doctorEmail = DemoDataSeeder.DoctorEmail(8);
        var doctor = await factory.SignInAsync(doctorEmail, DemoDataSeeder.DoctorPassword);

        await AuthClient(doctor.Token).ResendEmailConfirmationAsync(new ResendEmailConfirmationRequest(), cancellationToken: CancellationToken);

        await factory.RunOutboxUntilIdleAsync();
        Assert.DoesNotContain(
            RecordingEmailSender.Instance.SentTo(doctorEmail),
            message => message.TextBody.Contains("/Account/ConfirmEmail", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ResendEmailConfirmation_Unconfirmed_SendsAnotherEmail()
    {
        var email = TestAccounts.NewPatientEmail();
        var registered = await factory.RegisterPatientAsync(email);
        await factory.WaitForEmailsAsync(email);

        await AuthClient(registered.Token).ResendEmailConfirmationAsync(new ResendEmailConfirmationRequest(), cancellationToken: CancellationToken);

        var sent = await factory.WaitForEmailsAsync(email, count: 2);
        Assert.All(sent, message => Assert.StartsWith(ConfirmationLinkStart, ConfirmationLink(message.TextBody), StringComparison.Ordinal));
    }

    [Fact]
    public async Task ConfirmationEmail_UserDeletedBeforeSend_IsSkipped()
    {
        var userId = Guid.NewGuid();

        var message = await EnqueueAndWaitUntilClosedAsync(userId);

        Assert.Equal(OutboxStatus.Skipped, message.Status);
        Assert.Equal("identity.user-not-found", message.LastError);
    }

    [Fact]
    public async Task ConfirmationEmail_AddressAlreadyConfirmed_IsSkipped()
    {
        var doctor = await factory.SignInDoctorAsync(8);

        var message = await EnqueueAndWaitUntilClosedAsync(Guid.Parse(doctor.UserId));

        Assert.Equal(OutboxStatus.Skipped, message.Status);
        Assert.Equal("identity.already-confirmed", message.LastError);
    }

    private AuthService.AuthServiceClient AuthClient(string? accessToken = null) => new(factory.CreateInvoker(accessToken));

    private static async Task<string> GenerateTokenAsync(MedicalApiFactory host, Guid userId)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var token = await scope.ServiceProvider.GetRequiredService<IIdentityService>()
            .GenerateEmailConfirmationTokenAsync(new UserId(userId), CancellationToken);
        Assert.True(token.IsSuccess);
        return token.Value;
    }

    /// <summary>Queues a confirmation e-mail for <paramref name="userId"/> and runs the outbox until its row is closed.</summary>
    private async Task<OutboxMessage> EnqueueAndWaitUntilClosedAsync(Guid userId)
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<IOutbox>().Enqueue(new EmailConfirmationRequested(userId));
            Assert.True((await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken)).IsSuccess);
        }

        OutboxMessage? closed = null;
        await factory.RunOutboxUntilAsync(async () =>
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var id = userId.ToString();
            closed = await scope.ServiceProvider.GetRequiredService<MedicalDbContext>().OutboxMessages
                .Where(message => message.Type == "identity.email-confirmation-requested" && message.Payload.Contains(id)
                    && message.Status != OutboxStatus.Pending && message.Status != OutboxStatus.Processing)
                .FirstOrDefaultAsync(CancellationToken);
            return closed is not null;
        });

        return closed!;
    }

    private static string ConfirmationLink(string body) =>
        ConfirmationLinkPattern().Match(body) is { Success: true } match ? match.Value : string.Empty;

    [GeneratedRegex(@"https?://\S+/Account/ConfirmEmail\?\S+")]
    private static partial Regex ConfirmationLinkPattern();
}
