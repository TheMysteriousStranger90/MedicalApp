using Medical.Domain.Schedules;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Medical.Infrastructure.Persistence.Converters;

internal sealed class TimeSlotIdConverter() : ValueConverter<TimeSlotId, Guid>(id => id.Value, value => new TimeSlotId(value));
