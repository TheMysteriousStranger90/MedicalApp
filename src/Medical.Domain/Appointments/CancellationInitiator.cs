namespace Medical.Domain.Appointments;

/// <summary>Who cancelled an appointment; decides who is told about it.</summary>
public enum CancellationInitiator
{
    Patient = 1,
    Clinic = 2
}
