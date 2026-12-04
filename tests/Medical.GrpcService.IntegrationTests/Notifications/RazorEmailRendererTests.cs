using Medical.Application.Abstractions.Notifications;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.GrpcService.IntegrationTests.Notifications;

/// <summary>
/// The renderer itself is exercised by the templates' own tests (the appointment e-mails); here only its wiring in the host.
/// </summary>
public sealed class RazorEmailRendererTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task RenderAsync_NoTemplateRegisteredForModel_Throws()
    {
        var renderer = factory.Services.GetRequiredService<IEmailRenderer>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => renderer.RenderAsync(new UnregisteredModel(), TestContext.Current.CancellationToken));

        Assert.Contains(nameof(UnregisteredModel), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RenderAsync_ModelWithoutPlainTextVersion_Throws()
    {
        var renderer = factory.Services.GetRequiredService<IEmailRenderer>();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => renderer.RenderAsync(new object(), TestContext.Current.CancellationToken));
    }

    private sealed class UnregisteredModel : IEmailTemplateModel
    {
        public string ToText() => string.Empty;
    }
}
