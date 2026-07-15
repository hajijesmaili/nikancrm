using System.Globalization;

namespace NikanCRM.Helpers;

public static class PersianDateHelper
{
    private static readonly PersianCalendar Calendar = new();

    public static string ToPersianDate(this DateTime date)
    {
        var text = $"{Calendar.GetYear(date):0000}/{Calendar.GetMonth(date):00}/{Calendar.GetDayOfMonth(date):00}";
        return ToPersianDigits(text);
    }

    public static string ToPersianDate(this DateTime? date)
    {
        return date.HasValue ? date.Value.ToPersianDate() : "-";
    }

    public static string ToPersianDateTime(this DateTime date)
    {
        var text = $"{Calendar.GetYear(date):0000}/{Calendar.GetMonth(date):00}/{Calendar.GetDayOfMonth(date):00} {date:HH:mm}";
        return ToPersianDigits(text);
    }

    public static string ToPersianDateTime(this DateTime? date)
    {
        return date.HasValue ? date.Value.ToPersianDateTime() : "-";
    }

    public static string ToIsoDate(this DateTime date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static string ToIsoDate(this DateTime? date)
    {
        return date.HasValue ? date.Value.ToIsoDate() : string.Empty;
    }

    public static string ToIsoDateTime(this DateTime date)
    {
        return date.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
    }

    public static string ToIsoDateTime(this DateTime? date)
    {
        return date.HasValue ? date.Value.ToIsoDateTime() : string.Empty;
    }


    public static string ToPersianDayName(this DateTime date)
    {
        return date.DayOfWeek switch
        {
            DayOfWeek.Saturday => "شنبه",
            DayOfWeek.Sunday => "یکشنبه",
            DayOfWeek.Monday => "دوشنبه",
            DayOfWeek.Tuesday => "سه‌شنبه",
            DayOfWeek.Wednesday => "چهارشنبه",
            DayOfWeek.Thursday => "پنجشنبه",
            DayOfWeek.Friday => "جمعه",
            _ => string.Empty
        };
    }

    public static string ToPersianTime(this DateTime date)
    {
        return ToPersianDigits(date.ToString("HH:mm"));
    }

    public static string ToPersianDigits(object? value)
    {
        if (value == null) return string.Empty;
        var text = value.ToString() ?? string.Empty;
        var en = "0123456789";
        var fa = "۰۱۲۳۴۵۶۷۸۹";
        for (var i = 0; i < en.Length; i++) text = text.Replace(en[i], fa[i]);
        return text;
    }
}
