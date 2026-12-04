namespace Medical.Domain.Common;

internal static class Text
{
    /// <summary>Trims the value; returns null for null or whitespace.</summary>
    public static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static bool IsTooLong(string? value, int maxLength) => value is not null && value.Length > maxLength;
}
