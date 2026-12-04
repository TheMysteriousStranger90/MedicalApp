using Medical.Application.Abstractions.Notifications;
using Medical.Application.Features.Notifications.Appointments;
using Medical.Application.Features.Notifications.EmailConfirmation;
using Medical.Infrastructure.Notifications.Templates;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Medical.Infrastructure.Notifications;

internal static class EmailServiceCollectionExtensions
{
    /// <summary>
    /// Registers a template: <typeparamref name="TComponent"/> renders <typeparamref name="TModel"/> and receives it in
    /// its <c>Model</c> parameter. A second template for the same model throws at startup.
    /// </summary>
    public static IServiceCollection AddEmailTemplate<TModel, TComponent>(this IServiceCollection services)
        where TModel : class, IEmailTemplateModel
        where TComponent : IComponent
    {
        ArgumentNullException.ThrowIfNull(services);
        RegistryOf(services).Add(typeof(TModel), typeof(TComponent));
        return services;
    }

    /// <summary>The SMTP sender, the Razor renderer, the calendar invite writer, their options and the templates; called by <c>AddInfrastructure</c>.</summary>
    public static IServiceCollection AddEmail(this IServiceCollection services)
    {
        services.AddOptions<EmailOptions>().BindConfiguration(EmailOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();

        _ = RegistryOf(services);
        services.AddEmailTemplate<EmailConfirmationEmail, EmailConfirmationTemplate>();
        services.AddEmailTemplate<AppointmentBookedEmail, AppointmentBookedTemplate>();
        services.AddEmailTemplate<AppointmentCancelledEmail, AppointmentCancelledTemplate>();
        services.AddEmailTemplate<AppointmentReminderEmail, AppointmentReminderTemplate>();
        services.AddEmailTemplate<AppointmentCompletedEmail, AppointmentCompletedTemplate>();
        services.AddSingleton<ICalendarInviteWriter, IcsCalendarInviteWriter>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddSingleton<IEmailRenderer, RazorEmailRenderer>();
        return services;
    }

    private static EmailTemplateRegistry RegistryOf(IServiceCollection services)
    {
        var registry = services
            .Where(descriptor => !descriptor.IsKeyedService && descriptor.ServiceType == typeof(EmailTemplateRegistry))
            .Select(descriptor => descriptor.ImplementationInstance)
            .OfType<EmailTemplateRegistry>()
            .FirstOrDefault();
        if (registry is null)
        {
            registry = new EmailTemplateRegistry();
            services.AddSingleton(registry);
        }

        return registry;
    }
}
