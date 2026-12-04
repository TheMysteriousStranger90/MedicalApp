using Medical.Domain.MedicalRecords;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class LabResultConfiguration : IEntityTypeConfiguration<LabResult>
{
    public void Configure(EntityTypeBuilder<LabResult> builder)
    {
        builder.ToTable("LabResults");
        builder.HasKey(labResult => labResult.Id);
        builder.Property(labResult => labResult.Id).ValueGeneratedNever();

        builder.Property(labResult => labResult.TestName).HasMaxLength(MedicalRecord.MaxLabFieldLength).IsRequired();
        builder.Property(labResult => labResult.TestResult).HasMaxLength(MedicalRecord.MaxLabFieldLength).IsRequired();
        builder.Property(labResult => labResult.ReferenceRange).HasMaxLength(MedicalRecord.MaxLabFieldLength).IsRequired();
        builder.Property(labResult => labResult.LabName).HasMaxLength(MedicalRecord.MaxLabFieldLength);
        builder.Property(labResult => labResult.Comments).HasMaxLength(MedicalRecord.MaxLabFieldLength);
    }
}
