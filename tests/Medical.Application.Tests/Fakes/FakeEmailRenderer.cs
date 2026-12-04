using Medical.Application.Abstractions.Notifications;

namespace Medical.Application.Tests.Fakes;

/// <summary>
/// "Renders" the model as its record text, which lists every property, so a test can assert that a value is not part of
/// the model at all; the text part is the model's own plain-text version.
/// </summary>
internal sealed class FakeEmailRenderer : IEmailRenderer
{
    public Task<(string Html, string Text)> RenderAsync<TModel>(TModel model, CancellationToken cancellationToken)
        where TModel : class =>
        Task.FromResult((model.ToString() ?? string.Empty, ((IEmailTemplateModel)model).ToText()));
}
