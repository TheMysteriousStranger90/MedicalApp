using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;

namespace Medical.GrpcService.IntegrationTests.Notifications;

/// <summary>
/// A Mailpit instance (an SMTP server that keeps what it receives) in a container, read through its HTTP API.
/// The tag is the one docker-compose.override.yml uses for development.
/// </summary>
public sealed class MailpitContainer : IAsyncLifetime
{
    private const int SmtpPort = 1025;
    private const int ApiPort = 8025;

    private readonly IContainer container = new ContainerBuilder("axllent/mailpit:v1.34.1")
        .WithPortBinding(SmtpPort, assignRandomHostPort: true)
        .WithPortBinding(ApiPort, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(request => request.ForPort(ApiPort).ForPath("/api/v1/info")))
        .Build();

    private HttpClient api = new();

    public string Host => container.Hostname;

    public int MappedSmtpPort => container.GetMappedPublicPort(SmtpPort);

    public async ValueTask InitializeAsync()
    {
        await container.StartAsync(TestContext.Current.CancellationToken);
        api = new HttpClient { BaseAddress = new Uri($"http://{container.Hostname}:{container.GetMappedPublicPort(ApiPort)}/") };
    }

    public async ValueTask DisposeAsync()
    {
        api.Dispose();
        await container.DisposeAsync();
    }

    /// <summary>The messages addressed to <paramref name="recipient"/>, newest first, with their full content and source.</summary>
    public async Task<IReadOnlyList<MailpitMessage>> MessagesToAsync(string recipient, CancellationToken cancellationToken)
    {
        var list = await api.GetFromJsonAsync<MessageList>(new Uri("api/v1/messages", UriKind.Relative), cancellationToken)
            ?? throw new InvalidOperationException("Mailpit returned no message list.");

        List<MailpitMessage> messages = [];
        foreach (var summary in list.Messages.Where(message => message.To.Any(to => string.Equals(to.Address, recipient, StringComparison.OrdinalIgnoreCase))))
        {
            var message = await api.GetFromJsonAsync<MailpitMessage>(new Uri($"api/v1/message/{summary.Id}", UriKind.Relative), cancellationToken)
                ?? throw new InvalidOperationException("Mailpit returned no message.");
            var raw = await api.GetStringAsync(new Uri($"api/v1/message/{summary.Id}/raw", UriKind.Relative), cancellationToken);
            messages.Add(message with { Raw = raw });
        }

        return messages;
    }

    private sealed record MessageList([property: JsonPropertyName("messages")] IReadOnlyList<MessageSummary> Messages);

    private sealed record MessageSummary(
        [property: JsonPropertyName("ID")] string Id,
        [property: JsonPropertyName("To")] IReadOnlyList<MailpitAddress> To);
}

public sealed record MailpitAddress([property: JsonPropertyName("Address")] string Address);

public sealed record MailpitAttachment(
    [property: JsonPropertyName("FileName")] string FileName,
    [property: JsonPropertyName("ContentType")] string ContentType);

public sealed record MailpitMessage(
    [property: JsonPropertyName("MessageID")] string MessageId,
    [property: JsonPropertyName("Subject")] string Subject,
    [property: JsonPropertyName("Text")] string Text,
    [property: JsonPropertyName("HTML")] string Html,
    [property: JsonPropertyName("To")] IReadOnlyList<MailpitAddress> To,
    [property: JsonPropertyName("Attachments")] IReadOnlyList<MailpitAttachment> Attachments)
{
    /// <summary>The message as received (headers and MIME parts); Mailpit's JSON drops content-type parameters.</summary>
    public string Raw { get; init; } = string.Empty;
}
