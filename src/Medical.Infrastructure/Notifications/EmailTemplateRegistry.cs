namespace Medical.Infrastructure.Notifications;

/// <summary>Maps a template model type to the Razor component that renders it.</summary>
internal sealed class EmailTemplateRegistry
{
    private readonly Dictionary<Type, Type> components = [];

    public void Add(Type modelType, Type componentType)
    {
        if (!components.TryAdd(modelType, componentType))
        {
            throw new InvalidOperationException($"An e-mail template for {modelType} is already registered ({components[modelType]}).");
        }
    }

    public Type ComponentFor(Type modelType) =>
        components.TryGetValue(modelType, out var component)
            ? component
            : throw new InvalidOperationException($"No e-mail template is registered for {modelType}.");
}
