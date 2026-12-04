namespace Medical.GrpcService.IntegrationTests.Outbox;

/// <summary>One call of <see cref="RecordingPingHandler"/>, with what the runner put into the outbox context.</summary>
public sealed record PingCall(Guid PingId, Guid MessageId, int Attempt);
