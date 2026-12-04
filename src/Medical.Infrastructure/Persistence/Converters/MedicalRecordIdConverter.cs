using Medical.Domain.MedicalRecords;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Medical.Infrastructure.Persistence.Converters;

internal sealed class MedicalRecordIdConverter() : ValueConverter<MedicalRecordId, Guid>(id => id.Value, value => new MedicalRecordId(value));
