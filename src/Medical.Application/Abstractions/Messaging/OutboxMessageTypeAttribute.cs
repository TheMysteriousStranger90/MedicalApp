namespace Medical.Application.Abstractions.Messaging;

/// <summary>
/// The stable name stored with an outbox message, such as <c>notifications.appointment-booked</c>. Never derived from
/// the CLR name, so types can be renamed or moved without stranding rows already in the outbox.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class OutboxMessageTypeAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
