using Medical.Domain.MedicalRecords;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Medical.Infrastructure.Persistence.Converters;

internal sealed class LabResultIdConverter() : ValueConverter<LabResultId, Guid>(id => id.Value, value => new LabResultId(value));
