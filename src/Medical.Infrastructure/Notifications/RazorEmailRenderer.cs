using Medical.Application.Abstractions.Notifications;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;

namespace Medical.Infrastructure.Notifications;

/// <summary>
/// Renders e-mail templates (Razor components) outside of any web request with <see cref="HtmlRenderer"/>. The template
/// is chosen by the type of the model; Razor HTML-encodes every interpolated value. The text alternative comes from the
/// model itself (<see cref="IEmailTemplateModel.ToText"/>).
/// </summary>
internal sealed class RazorEmailRenderer : IEmailRenderer, IAsyncDisposable
{
    private readonly HtmlRenderer renderer;
    private readonly EmailTemplateRegistry registry;

    public RazorEmailRenderer(IServiceProvider services, ILoggerFactory loggerFactory, EmailTemplateRegistry registry)
    {
        this.registry = registry;
        renderer = new HtmlRenderer(services, loggerFactory);
    }

    public async Task<(string Html, string Text)> RenderAsync<TModel>(TModel model, CancellationToken cancellationToken)
        where TModel : class
    {
        ArgumentNullException.ThrowIfNull(model);
        cancellationToken.ThrowIfCancellationRequested();

        if (model is not IEmailTemplateModel templateModel)
        {
            throw new InvalidOperationException($"{typeof(TModel)} must implement {nameof(IEmailTemplateModel)}.");
        }

        var component = registry.ComponentFor(typeof(TModel));
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?> { ["Model"] = model });

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = await renderer.RenderComponentAsync(component, parameters);
            return root.ToHtmlString();
        });

        return (html, templateModel.ToText());
    }

    public ValueTask DisposeAsync() => renderer.DisposeAsync();
}
