namespace Medical.Infrastructure.Outbox;

/// <summary>What the claim statement returns for each message it leased.</summary>
internal sealed record OutboxMessageRow(Guid Id, string Type, string Payload, int Attempts);
