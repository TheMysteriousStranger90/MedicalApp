using System.Net;
using System.Net.Sockets;
using System.Text;
using Medical.Application.Abstractions.Notifications;
using Medical.Infrastructure.Notifications;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Medical.GrpcService.IntegrationTests.Notifications;

public sealed class SmtpEmailSenderTests(MailpitContainer mailpit) : IClassFixture<MailpitContainer>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SendAsync_ValidMessage_DeliversHtmlTextAndAttachment()
    {
        var sender = CreateSender(mailpit.Host, mailpit.MappedSmtpPort);
        var messageId = Guid.NewGuid();
        var recipient = $"{messageId:N}@example.test";
        var invite = Encoding.UTF8.GetBytes("BEGIN:VCALENDAR\r\nVERSION:2.0\r\nEND:VCALENDAR\r\n");
        var message = new EmailMessage(
            recipient,
            "Appointment confirmed",
            "<p>See you <b>soon</b>.</p>",
            "See you soon.",
            [new EmailAttachment("invite.ics", "text/calendar; method=REQUEST", invite)],
            messageId);

        var result = await sender.SendAsync(message, CancellationToken);

        Assert.True(result.IsSuccess);
        var delivered = Assert.Single(await mailpit.MessagesToAsync(recipient, CancellationToken));
        Assert.Equal("Appointment confirmed", delivered.Subject);
        Assert.Equal($"{messageId:D}@medicalapp", delivered.MessageId.Trim('<', '>'));
        Assert.Contains("See you soon.", delivered.Text, StringComparison.Ordinal);
        Assert.Contains("<b>soon</b>", delivered.Html, StringComparison.Ordinal);
        var attachment = Assert.Single(delivered.Attachments);
        Assert.Equal("invite.ics", attachment.FileName);
        Assert.Equal("text/calendar", attachment.ContentType);
        Assert.Contains("text/calendar; method=REQUEST", delivered.Raw, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendAsync_ServerUnreachable_ReturnsSmtpUnavailable()
    {
        var sender = CreateSender(IPAddress.Loopback.ToString(), UnusedPort());

        var result = await sender.SendAsync(SimpleMessage("someone@example.test"), CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(NotificationErrors.SmtpUnavailable, result.Error);
    }

    [Fact]
    public async Task SendAsync_RecipientIsNotAnAddress_ReturnsRecipientRejected()
    {
        var sender = CreateSender(mailpit.Host, mailpit.MappedSmtpPort);

        var result = await sender.SendAsync(SimpleMessage("not an address"), CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(NotificationErrors.RecipientRejected, result.Error);
    }

    [Fact]
    public async Task SendAsync_TokenAlreadyCancelled_ThrowsOperationCanceled()
    {
        var sender = CreateSender(mailpit.Host, mailpit.MappedSmtpPort);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sender.SendAsync(SimpleMessage($"{Guid.NewGuid():N}@example.test"), cancelled.Token));
    }

    [Fact]
    public async Task SendAsync_ConnectionDroppedOnQuitAfterMessageAccepted_ReturnsSuccess()
    {
        await using var server = new FakeSmtpServer();
        var sender = CreateSender(IPAddress.Loopback.ToString(), server.Port);

        var result = await sender.SendAsync(SimpleMessage("someone@example.test"), CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, server.AcceptedMessages);
    }

    [Fact]
    public async Task SendAsync_TokenCancelledDuringQuitAfterMessageAccepted_ReturnsSuccess()
    {
        using var lease = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        await using var server = new FakeSmtpServer(onQuit: lease.Cancel);
        var sender = CreateSender(IPAddress.Loopback.ToString(), server.Port);

        var result = await sender.SendAsync(SimpleMessage("someone@example.test"), lease.Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, server.AcceptedMessages);
    }

    [Fact]
    public async Task SendAsync_RecipientRejectedPermanently_ReturnsRecipientRejected()
    {
        await using var server = new FakeSmtpServer(recipientReply: "550 5.1.1 No such user");
        var sender = CreateSender(IPAddress.Loopback.ToString(), server.Port);

        var result = await sender.SendAsync(SimpleMessage("someone@example.test"), CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(NotificationErrors.RecipientRejected, result.Error);
        Assert.Equal(0, server.AcceptedMessages);
    }

    [Fact]
    public async Task SendAsync_RecipientDeferred_ReturnsSmtpUnavailable()
    {
        await using var server = new FakeSmtpServer(recipientReply: "451 4.3.0 Try again later");
        var sender = CreateSender(IPAddress.Loopback.ToString(), server.Port);

        var result = await sender.SendAsync(SimpleMessage("someone@example.test"), CancellationToken);

        Assert.True(result.IsFailure);
        Assert.Equal(NotificationErrors.SmtpUnavailable, result.Error);
        Assert.Equal(0, server.AcceptedMessages);
    }

    private static EmailMessage SimpleMessage(string to) =>
        new(to, "Subject", "<p>Body</p>", "Body", [], Guid.NewGuid());

    private static SmtpEmailSender CreateSender(string host, int port) =>
        new(
            Options.Create(new EmailOptions
            {
                Host = host,
                Port = port,
                Security = EmailSecurity.None,
                FromAddress = "no-reply@medicalapp.local",
                FromName = "MedicalApp"
            }),
            TimeProvider.System,
            NullLogger<SmtpEmailSender>.Instance);

    /// <summary>A local port nothing listens on: bind to a free one and release it.</summary>
    internal static int UnusedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
