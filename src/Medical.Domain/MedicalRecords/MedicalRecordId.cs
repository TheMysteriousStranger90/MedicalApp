namespace Medical.Domain.MedicalRecords;

public readonly record struct MedicalRecordId(Guid Value)
{
    public static MedicalRecordId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
