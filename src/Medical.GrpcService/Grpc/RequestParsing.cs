using Google.Protobuf.WellKnownTypes;
using Medical.Contracts.V1;
using DomainAppointmentStatus = Medical.Domain.Appointments.AppointmentStatus;
using DomainGender = Medical.Domain.Patients.Gender;

namespace Medical.GrpcService.Grpc;

/// <summary>Reads proto request fields into application types; malformed input is INVALID_ARGUMENT with the field name.</summary>
internal static class RequestParsing
{
    public static Guid ParseId(string value, string field) =>
        Guid.TryParse(value, out var id) && id != Guid.Empty
            ? id
            : throw ErrorMapping.InvalidArgument(field, "Must be a valid identifier.");

    public static Guid? ParseOptionalId(string value, string field) =>
        string.IsNullOrEmpty(value) ? null : ParseId(value, field);

    public static DateOnly ToDateOnly(this Date? date, string field) =>
        date.ToOptionalDateOnly(field) ?? throw ErrorMapping.InvalidArgument(field, "Is required.");

    public static DateOnly? ToOptionalDateOnly(this Date? date, string field)
    {
        if (date is null)
        {
            return null;
        }

        try
        {
            return new DateOnly(date.Year, date.Month, date.Day);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw ErrorMapping.InvalidArgument(field, "Is not a valid calendar date.");
        }
    }

    public static TimeOnly ToTimeOnly(this TimeOfDay? time, string field) =>
        time.ToOptionalTimeOnly(field) ?? throw ErrorMapping.InvalidArgument(field, "Is required.");

    public static TimeOnly? ToOptionalTimeOnly(this TimeOfDay? time, string field)
    {
        if (time is null)
        {
            return null;
        }

        return time.Hours is >= 0 and < 24 && time.Minutes is >= 0 and < 60
            ? new TimeOnly(time.Hours, time.Minutes)
            : throw ErrorMapping.InvalidArgument(field, "Must be a time of day between 00:00 and 23:59.");
    }

    public static DayOfWeek ToDayOfWeek(this Weekday weekday, string field) => weekday switch
    {
        Weekday.Monday => DayOfWeek.Monday,
        Weekday.Tuesday => DayOfWeek.Tuesday,
        Weekday.Wednesday => DayOfWeek.Wednesday,
        Weekday.Thursday => DayOfWeek.Thursday,
        Weekday.Friday => DayOfWeek.Friday,
        Weekday.Saturday => DayOfWeek.Saturday,
        Weekday.Sunday => DayOfWeek.Sunday,
        _ => throw ErrorMapping.InvalidArgument(field, "Must be a day of the week.")
    };

    public static DomainGender ToDomain(this Gender gender, string field) => gender switch
    {
        Gender.Male => DomainGender.Male,
        Gender.Female => DomainGender.Female,
        _ => throw ErrorMapping.InvalidArgument(field, "Must be specified.")
    };

    public static DomainAppointmentStatus? ToDomainFilter(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => DomainAppointmentStatus.Scheduled,
        AppointmentStatus.Completed => DomainAppointmentStatus.Completed,
        AppointmentStatus.Cancelled => DomainAppointmentStatus.Cancelled,
        _ => null
    };

    public static DateTimeOffset? ToOptionalDateTimeOffset(this Timestamp? timestamp) => timestamp?.ToDateTimeOffset();

    /// <summary>Proto3 strings cannot be null; an empty optional text means "not given".</summary>
    public static string? NullIfEmpty(this string value) => string.IsNullOrEmpty(value) ? null : value;
}
