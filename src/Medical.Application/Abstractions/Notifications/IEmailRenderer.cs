namespace Medical.Application.Abstractions.Notifications;

/// <summary>Renders an e-mail body from a template model.</summary>
public interface IEmailRenderer
{
    /// <summary>
    /// Renders the template registered for <typeparamref name="TModel"/> into HTML (inside the shared layout) and a
    /// plain-text alternative. Every value of the model is HTML-encoded in the HTML part.
    /// </summary>
    Task<(string Html, string Text)> RenderAsync<TModel>(TModel model, CancellationToken cancellationToken)
        where TModel : class;
}
