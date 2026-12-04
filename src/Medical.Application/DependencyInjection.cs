using FluentValidation;
using Medical.Application.Behaviors;
using Medical.Application.Common;
using Medical.Application.Features.Notifications.Appointments;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Medical.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers use cases, validators and pipeline behaviors. The host binds <see cref="ClinicOptions"/> and
    /// <see cref="NotificationOptions"/>.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services, string? mediatRLicenseKey)
    {
        services.AddMediatR(configuration =>
        {
            configuration.LicenseKey = mediatRLicenseKey;
            configuration.RegisterServicesFromAssemblyContaining<ClinicCalendar>();

            // Order matters: measure and log everything, refuse unauthorized callers before telling them what is invalid.
            configuration.AddOpenBehavior(typeof(RequestTelemetryBehavior<,>));
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(AuthorizationBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssemblyContaining<ClinicCalendar>(includeInternalTypes: true);
        services.AddSingleton<IValidateOptions<ClinicOptions>, ClinicOptionsValidator>();
        services.AddSingleton<IValidateOptions<NotificationOptions>, NotificationOptionsValidator>();
        services.AddSingleton<ClinicCalendar>();
        services.AddSingleton<ApplicationTelemetry>();
        services.AddSingleton<ClinicTimeFormatter>();
        services.AddScoped<AppointmentMailer>();

        return services;
    }
}
