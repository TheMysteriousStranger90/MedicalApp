namespace Medical.Domain.MedicalRecords;

public readonly record struct LabResultId(Guid Value)
{
    public static LabResultId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
