namespace Medical.Infrastructure.Outbox;

/// <summary>One stable name to CLR type mapping, added to the container by <c>AddOutboxHandlersFrom</c>.</summary>
internal sealed record OutboxMessageTypeRegistration(string Name, Type MessageType);
