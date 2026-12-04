using System.Globalization;
using Medical.Contracts.V1;

namespace Medical.Client.Formatting;

/// <summary>Conversions between proto value types and .NET types, for forms and views.</summary>
public static class ContractConversions
{
    private const decimal NanosPerUnit = 1_000_000_000m;

    public static decimal ToDecimal(this Money money)
    {
        ArgumentNullException.ThrowIfNull(money);
        return money.Units + (money.Nanos / NanosPerUnit);
    }

    public static string ToDisplay(this Money? money, IFormatProvider culture) =>
        money is null ? string.Empty : string.Create(culture, $"{money.ToDecimal():N2} {money.CurrencyCode}");

    public static Date ToProto(this DateOnly date) => new() { Year = date.Year, Month = date.Month, Day = date.Day };

    public static DateOnly? ToDateOnly(this Date? date) =>
        date is null || date.Year == 0 ? null : new DateOnly(date.Year, date.Month, date.Day);

    public static TimeOfDay ToProto(this TimeOnly time) => new() { Hours = time.Hour, Minutes = time.Minute };

    public static TimeOnly ToTimeOnly(this TimeOfDay? time) => time is null ? default : new TimeOnly(time.Hours, time.Minutes);

    public static string ToDisplay(this TimeOfDay? time) => time.ToTimeOnly().ToString("HH:mm", CultureInfo.InvariantCulture);

    public static Weekday ToProto(this DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => Weekday.Monday,
        DayOfWeek.Tuesday => Weekday.Tuesday,
        DayOfWeek.Wednesday => Weekday.Wednesday,
        DayOfWeek.Thursday => Weekday.Thursday,
        DayOfWeek.Friday => Weekday.Friday,
        DayOfWeek.Saturday => Weekday.Saturday,
        DayOfWeek.Sunday => Weekday.Sunday,
        _ => Weekday.Unspecified
    };

    public static DayOfWeek ToDayOfWeek(this Weekday day) => day switch
    {
        Weekday.Tuesday => DayOfWeek.Tuesday,
        Weekday.Wednesday => DayOfWeek.Wednesday,
        Weekday.Thursday => DayOfWeek.Thursday,
        Weekday.Friday => DayOfWeek.Friday,
        Weekday.Saturday => DayOfWeek.Saturday,
        Weekday.Sunday => DayOfWeek.Sunday,
        _ => DayOfWeek.Monday
    };

    public static string ToDisplay(this Gender gender) => gender switch
    {
        Gender.Male => "Male",
        Gender.Female => "Female",
        _ => "Not specified"
    };

    public static string ToDisplay(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => "Scheduled",
        AppointmentStatus.Completed => "Completed",
        AppointmentStatus.Cancelled => "Cancelled",
        _ => "Unknown"
    };

    public static string ToBadgeClass(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Scheduled => "bg-primary",
        AppointmentStatus.Completed => "bg-success",
        AppointmentStatus.Cancelled => "bg-secondary",
        _ => "bg-light text-dark"
    };
}
