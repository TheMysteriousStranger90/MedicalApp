using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Medical.Infrastructure.Persistence.Queries;

/// <summary>Opaque page tokens. Clients treat them as strings; the server reads the offset back.</summary>
internal static class OffsetPageToken
{
    private const string Prefix = "o:";

    public static string Create(int offset) =>
        Base64Url.EncodeToString(Encoding.UTF8.GetBytes(Prefix + offset.ToString(CultureInfo.InvariantCulture)));

    public static bool TryRead(string? token, out int offset)
    {
        offset = 0;
        if (token is null)
        {
            return true;
        }

        try
        {
            var text = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(token));
            return text.StartsWith(Prefix, StringComparison.Ordinal)
                && int.TryParse(text.AsSpan(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out offset);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
