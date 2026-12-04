using Medical.Application.Abstractions.Notifications;
using Medical.Application.Features.Notifications.Appointments;
using Medical.GrpcService.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Medical.GrpcService.IntegrationTests.Notifications;

/// <summary>
/// The renderer as the host wires it: real templates, HTML encoding, errors for unknown models.
/// </summary>
public sealed class RazorEmailRendererTests(MedicalApiFactory factory)
{
    [Fact]
    public async Task Render_NameWithMarkup_IsHtmlEncoded()
    {
        var renderer = factory.Services.GetRequiredService<IEmailRenderer>();
        var model = new AppointmentBookedEmail(
            NotificationRecipient.Doctor,
            new ClinicTime("Monday, December 7, 2026", "9:00 AM", "Coordinated Universal Time"),
            "<b>Eve</b>",
            "Cardiology",
            "<b>Eve</b>",
            "https://localhost:7082/Appointments/Details/0f8fad5b-d9cb-469f-a165-70867728950e");

        var (html, _) = await renderer.RenderAsync(model, TestContext.Current.CancellationToken);

        Assert.Contains("&lt;b&gt;Eve&lt;/b&gt;", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>Eve", html, StringComparison.Ordinal);
    }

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
