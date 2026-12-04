using Medical.Domain.Appointments;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Medical.Infrastructure.Persistence.Converters;

internal sealed class AppointmentIdConverter() : ValueConverter<AppointmentId, Guid>(id => id.Value, value => new AppointmentId(value));
