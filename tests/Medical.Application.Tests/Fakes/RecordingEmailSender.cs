using Medical.Application.Abstractions.Notifications;
using Medical.Domain.Common;

namespace Medical.Application.Tests.Fakes;

/// <summary>Records the e-mails it is asked to send, or fails with <see cref="Failure"/> when it is set.</summary>
internal sealed class RecordingEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = [];

    public Error? Failure { get; set; }

    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (Failure is { } failure)
        {
            return Task.FromResult<Result>(failure);
        }

        Sent.Add(message);
        return Task.FromResult(Result.Success());
    }
}
