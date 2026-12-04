using System.Reflection;
using Medical.Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.Infrastructure.Outbox;

public static class OutboxServiceCollectionExtensions
{
    /// <summary>
    /// Registers every <see cref="IOutboxMessageHandler{TMessage}"/> of <paramref name="assembly"/> (scoped) and maps the
    /// stable name of its message type. Can be called for several assemblies; registering the same assembly twice is a
    /// no-op. A name already used by another type, a second handler for a message, or a handled message without
    /// <see cref="OutboxMessageTypeAttribute"/> throws at startup.
    /// </summary>
    public static IServiceCollection AddOutboxHandlersFrom(this IServiceCollection services, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assembly);

        var handlers = assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IOutboxMessageHandler<>))
                .Select(contract => (Handler: type, Contract: contract, Message: contract.GetGenericArguments()[0])))
            .ToList();

        foreach (var (handler, contract, message) in handlers)
        {
            var name = OutboxMessageTypes.NameOf(message)
                ?? throw new InvalidOperationException(
                    $"Outbox message {message} (handled by {handler}) has no [{nameof(OutboxMessageTypeAttribute)}] name.");

            var existing = services
                .Where(descriptor => !descriptor.IsKeyedService)
                .Select(descriptor => descriptor.ImplementationInstance)
                .OfType<OutboxMessageTypeRegistration>()
                .FirstOrDefault(registration => registration.Name == name || registration.MessageType == message);
            if (existing is not null)
            {
                var alreadyRegistered = existing.Name == name && existing.MessageType == message && services.Any(descriptor =>
                    !descriptor.IsKeyedService && descriptor.ServiceType == contract && descriptor.ImplementationType == handler);
                if (alreadyRegistered)
                {
                    continue;
                }

                throw new InvalidOperationException(existing.MessageType == message
                    ? $"Outbox message '{name}' already has a handler; {handler} would be a second one."
                    : $"Outbox message name '{name}' of {message} is already used by {existing.MessageType}.");
            }

            services.AddSingleton(new OutboxMessageTypeRegistration(name, message));
            services.AddScoped(contract, handler);
        }

        return services;
    }

    /// <summary>Runs <see cref="IOutboxRunner"/> in the background of this instance.</summary>
    public static IServiceCollection AddOutboxProcessor(this IServiceCollection services) =>
        services.AddHostedService<OutboxProcessor>();

    /// <summary>The outbox port, runner, registry and telemetry; called by <c>AddInfrastructure</c>.</summary>
    internal static IServiceCollection AddOutbox(this IServiceCollection services)
    {
        services.AddOptions<OutboxOptions>()
            .BindConfiguration(OutboxOptions.SectionName)
            .Validate(
                outbox => outbox.PollInterval > TimeSpan.Zero && outbox.BatchSize > 0 && outbox.LeaseDuration > TimeSpan.Zero
                    && outbox.MaxAttempts > 0 && outbox.RetentionDays > 0,
                "Outbox:PollInterval, BatchSize, LeaseDuration, MaxAttempts and RetentionDays must be positive.")
            .Validate(
                outbox => outbox.LeaseSafetyMargin > TimeSpan.Zero && outbox.LeaseSafetyMargin < outbox.LeaseDuration,
                "Outbox:LeaseSafetyMargin must be positive and shorter than Outbox:LeaseDuration.")
            .ValidateOnStart();

        services.AddScoped<IOutbox, EfOutbox>();
        services.AddScoped<OutboxContext>();
        services.AddSingleton<OutboxMessageTypes>();
        services.AddSingleton<OutboxTelemetry>();
        services.AddSingleton<IOutboxRunner, OutboxRunner>();

        return services;
    }
}
