using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Medical.GrpcService.IntegrationTests.Notifications;

/// <summary>
/// A minimal SMTP server on a loopback port for the replies Mailpit cannot be told to give: a configurable answer to
/// <c>RCPT TO</c>, and a connection dropped (without a reply) on <c>QUIT</c> after the message was accepted.
/// One connection at a time; no extensions are advertised, so the client talks plain SMTP without pipelining.
/// </summary>
internal sealed class FakeSmtpServer : IAsyncDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource stopping = new();
    private readonly string recipientReply;
    private readonly Action? onQuit;
    private readonly Task serving;
    private int acceptedMessages;

    /// <param name="recipientReply">The reply line to every <c>RCPT TO</c>, e.g. <c>550 5.1.1 No such user</c>.</param>
    /// <param name="onQuit">Runs when <c>QUIT</c> arrives, before the connection is dropped.</param>
    public FakeSmtpServer(string recipientReply = "250 2.1.5 OK", Action? onQuit = null)
    {
        this.recipientReply = recipientReply;
        this.onQuit = onQuit;
        listener.Start();
        serving = ServeAsync(stopping.Token);
    }

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    /// <summary>Messages answered with 250 after <c>DATA</c>: from the client's point of view, sent.</summary>
    public int AcceptedMessages => Volatile.Read(ref acceptedMessages);

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();
        listener.Stop();
        try
        {
            await serving;
        }
        catch (OperationCanceledException)
        {
            // Stopped while waiting for a connection.
        }
        catch (SocketException)
        {
            // The listener was stopped under a pending accept.
        }

        stopping.Dispose();
    }

    private async Task ServeAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            using var connection = await listener.AcceptTcpClientAsync(cancellationToken);
            try
            {
                await HandleAsync(connection, cancellationToken);
            }
            catch (IOException)
            {
                // The client went away mid-conversation (e.g. after a rejected recipient).
            }
        }
    }

    private async Task HandleAsync(TcpClient connection, CancellationToken cancellationToken)
    {
        var stream = connection.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        await using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true) { NewLine = "\r\n", AutoFlush = true };

        await writer.WriteLineAsync("220 fake.test ESMTP");
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            var command = line.Length >= 4 ? line[..4].ToUpperInvariant() : line.ToUpperInvariant();
            switch (command)
            {
                case "EHLO" or "HELO":
                    await writer.WriteLineAsync("250 fake.test");
                    break;
                case "MAIL":
                    await writer.WriteLineAsync("250 2.1.0 OK");
                    break;
                case "RCPT":
                    await writer.WriteLineAsync(recipientReply);
                    break;
                case "DATA":
                    await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                    string? data;
                    do
                    {
                        data = await reader.ReadLineAsync(cancellationToken);
                    }
                    while (data is not null && data != ".");

                    Interlocked.Increment(ref acceptedMessages);
                    await writer.WriteLineAsync("250 2.0.0 Queued");
                    break;
                case "RSET" or "NOOP":
                    await writer.WriteLineAsync("250 2.0.0 OK");
                    break;
                case "QUIT":
                    // The message is already accepted; the server goes away without answering.
                    onQuit?.Invoke();
                    connection.Client.Close();
                    return;
                default:
                    await writer.WriteLineAsync("502 5.5.2 Command not recognized");
                    break;
            }
        }
    }
}
