using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Carpediem.Modules.Events.Application.Drafts;

internal static partial class CairoDraftDate
{
    private static readonly Dictionary<string, DayOfWeek> Weekdays = new(StringComparer.Ordinal)
    {
        ["sunday"] = DayOfWeek.Sunday, ["الاحد"] = DayOfWeek.Sunday,
        ["monday"] = DayOfWeek.Monday, ["الاثنين"] = DayOfWeek.Monday, ["الاتنين"] = DayOfWeek.Monday,
        ["tuesday"] = DayOfWeek.Tuesday, ["الثلاثاء"] = DayOfWeek.Tuesday, ["التلات"] = DayOfWeek.Tuesday,
        ["wednesday"] = DayOfWeek.Wednesday, ["الاربعاء"] = DayOfWeek.Wednesday,
        ["thursday"] = DayOfWeek.Thursday, ["الخميس"] = DayOfWeek.Thursday,
        ["friday"] = DayOfWeek.Friday, ["الجمعة"] = DayOfWeek.Friday,
        ["saturday"] = DayOfWeek.Saturday, ["السبت"] = DayOfWeek.Saturday
    };

    public static DateOnly? Parse(string? text, DateOnly today)
    {
        var value = Normalize(text);
        if (value is "today" or "اليوم" or "النهارده" or "النهاردة") return today;
        if (value is "tomorrow" or "غدا" or "غد" or "بكرة" or "بكره") return today.AddDays(1);
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;
        if (DateOnly.TryParseExact(value, "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) && date.Day > 12)
            return date;
        var weekday = value.StartsWith("next ", StringComparison.Ordinal) ? value[5..]
            : value.EndsWith(" الجاية", StringComparison.Ordinal) ? value[..^7]
            : value.EndsWith(" القادم", StringComparison.Ordinal) ? value[..^7]
            : value.EndsWith(" القادمة", StringComparison.Ordinal) ? value[..^8] : "";
        if (Weekdays.TryGetValue(weekday.Trim(), out var day))
        {
            var distance = ((int)day - (int)today.DayOfWeek + 7) % 7;
            return today.AddDays(distance == 0 ? 7 : distance);
        }
        return null;
    }

    public static TimeOnly? ParseTime(string? text)
    {
        var value = Normalize(text);
        value = ArabicMorning().Replace(value, " am");
        value = ArabicEvening().Replace(value, " pm");
        string[] formats = ["H:mm", "HH:mm", "h:mm tt", "h tt", "h:mmtt", "htt"];
        return TimeOnly.TryParseExact(value, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time : null;
    }

    private static string Normalize(string? text)
    {
        var builder = new StringBuilder();
        foreach (var character in text ?? "")
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            builder.Append(character switch
            {
                >= '٠' and <= '٩' => (char)('0' + character - '٠'),
                >= '۰' and <= '۹' => (char)('0' + character - '۰'),
                'أ' or 'إ' or 'آ' => 'ا',
                _ => char.ToLowerInvariant(character)
            });
        }
        return WhiteSpace().Replace(builder.ToString().Trim(), " ");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();

    [GeneratedRegex(@"\s*(ص|صباحا|الصبح)$")]
    private static partial Regex ArabicMorning();

    [GeneratedRegex(@"\s*(م|مساء|مساءا|بالليل)$")]
    private static partial Regex ArabicEvening();
}
