using Medical.Domain.Doctors;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Medical.Infrastructure.Persistence.Converters;

internal sealed class DoctorIdConverter() : ValueConverter<DoctorId, Guid>(id => id.Value, value => new DoctorId(value));
