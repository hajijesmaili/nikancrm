using System.Globalization;

namespace NikanCRM.Services;

public interface ISystemClock
{
    DateTimeOffset UtcNow { get; }
    DateTimeOffset TehranNow { get; }
    string GetJalaliDateTime(DateTimeOffset? value = null);
}

public sealed class SystemClock : ISystemClock
{
    private static readonly TimeZoneInfo TehranTimeZone = ResolveTehranTimeZone();
    private static readonly PersianCalendar PersianCalendar = new();

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateTimeOffset TehranNow => TimeZoneInfo.ConvertTime(UtcNow, TehranTimeZone);

    public string GetJalaliDateTime(DateTimeOffset? value = null)
    {
        var tehran = value.HasValue
            ? TimeZoneInfo.ConvertTime(value.Value, TehranTimeZone)
            : TehranNow;

        var local = tehran.DateTime;
        var weekDay = local.DayOfWeek switch
        {
            DayOfWeek.Saturday => "شنبه",
            DayOfWeek.Sunday => "یکشنبه",
            DayOfWeek.Monday => "دوشنبه",
            DayOfWeek.Tuesday => "سه‌شنبه",
            DayOfWeek.Wednesday => "چهارشنبه",
            DayOfWeek.Thursday => "پنج‌شنبه",
            DayOfWeek.Friday => "جمعه",
            _ => string.Empty
        };

        return $"{weekDay} {PersianCalendar.GetYear(local):0000}/{PersianCalendar.GetMonth(local):00}/{PersianCalendar.GetDayOfMonth(local):00} {local:HH:mm:ss}";
    }

    private static TimeZoneInfo ResolveTehranTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        }
    }
}
