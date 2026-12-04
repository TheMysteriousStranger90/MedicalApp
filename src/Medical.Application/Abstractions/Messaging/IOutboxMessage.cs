namespace Medical.Application.Abstractions.Messaging;

/// <summary>
/// A message stored in the outbox in the same transaction as the change that caused it and handled later in the
/// background. It carries ids and immutable facts only (no e-mail addresses or names) and needs an
/// <see cref="OutboxMessageTypeAttribute"/> with a stable name.
/// </summary>
public interface IOutboxMessage;
