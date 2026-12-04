using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Medical.Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.Infrastructure.Outbox;

/// <summary>
/// Maps the stable names of handled outbox messages to their CLR types and dispatches a message to its
/// <see cref="IOutboxMessageHandler{TMessage}"/> through a delegate compiled once per type.
/// </summary>
internal sealed class OutboxMessageTypes
{
    private static readonly MethodInfo DispatchMethod =
        typeof(OutboxMessageTypes).GetMethod(nameof(DispatchToHandlerAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly Dictionary<string, Type> typesByName;
    private readonly Dictionary<Type, Func<object, IServiceProvider, CancellationToken, Task<OutboxResult>>> dispatchers;

    public OutboxMessageTypes(IEnumerable<OutboxMessageTypeRegistration> registrations)
    {
        ArgumentNullException.ThrowIfNull(registrations);

        var all = registrations.ToList();
        typesByName = all.ToDictionary(registration => registration.Name, registration => registration.MessageType, StringComparer.Ordinal);
        dispatchers = all.ToDictionary(
            registration => registration.MessageType,
            registration => DispatchMethod.MakeGenericMethod(registration.MessageType)
                .CreateDelegate<Func<object, IServiceProvider, CancellationToken, Task<OutboxResult>>>());
    }

    /// <summary>The stable name declared by <see cref="OutboxMessageTypeAttribute"/>, or null when the type has none.</summary>
    public static string? NameOf(Type messageType) =>
        messageType.GetCustomAttribute<OutboxMessageTypeAttribute>(inherit: false)?.Name;

    public bool TryGetMessageType(string name, [NotNullWhen(true)] out Type? messageType) =>
        typesByName.TryGetValue(name, out messageType);

    /// <summary>Resolves the handler of <paramref name="message"/> from <paramref name="services"/> and calls it.</summary>
    public Task<OutboxResult> DispatchAsync(object message, IServiceProvider services, CancellationToken cancellationToken) =>
        dispatchers[message.GetType()](message, services, cancellationToken);

    private static Task<OutboxResult> DispatchToHandlerAsync<TMessage>(object message, IServiceProvider services, CancellationToken cancellationToken)
        where TMessage : IOutboxMessage =>
        services.GetRequiredService<IOutboxMessageHandler<TMessage>>().HandleAsync((TMessage)message, cancellationToken);
}
