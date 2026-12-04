namespace Medical.Domain.Doctors;

public readonly record struct DoctorId(Guid Value)
{
    public static DoctorId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
