using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace DevHangar.Data;

/// <summary>
/// SQLite cannot order DateTimeOffset values natively, so they are stored as sortable UTC text.
/// </summary>
public class DateTimeOffsetTextConverter()
    : ValueConverter<DateTimeOffset, string>(
        value => ToText(value),
        text => FromText(text))
{
    private static string ToText(DateTimeOffset value)
    {
        return value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
    }

    private static DateTimeOffset FromText(string text)
    {
        return DateTimeOffset.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
