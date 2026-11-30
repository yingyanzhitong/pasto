using System.Globalization;

namespace Pasto.Core;

public static class ClipboardCardTime
{
    public static string Absolute(DateTimeOffset date, TimeZoneInfo? zone = null) =>
        TimeZoneInfo.ConvertTime(date, zone ?? TimeZoneInfo.Local).ToString("yyyy年M月d日 HH:mm", CultureInfo.InvariantCulture);

    public static string Relative(DateTimeOffset date, DateTimeOffset reference, bool compact, TimeZoneInfo? zone = null)
    {
        var future = date > reference;
        compact &= !future;
        var elapsed = (reference - date).Duration();
        if (elapsed.TotalSeconds < 1) return "现在";

        zone ??= TimeZoneInfo.Local;
        var start = TimeZoneInfo.ConvertTime(future ? reference : date, zone).DateTime;
        var end = TimeZoneInfo.ConvertTime(future ? date : reference, zone).DateTime;
        var months = (end.Year - start.Year) * 12 + end.Month - start.Month;
        // Foundation's abbreviated components use clipped calendar anniversaries.
        // The named formatter waits for the original day and time of the month.
        if (months > 0 && (compact ? start.AddMonths(months) > end :
            end.Day < start.Day || (end.Day == start.Day && end.TimeOfDay < start.TimeOfDay))) months--;
        if (months >= 12) return Amount(months / 12, "年", compact, future);
        if (months > 0) return Amount(months, "个月", compact, future);

        var days = (end.Date - start.Date).Days;
        if (days > 0 && end.TimeOfDay < start.TimeOfDay) days--;
        if (!compact && days >= 7) return Amount(days / 7, "周", compact, future);
        if (days > 0) return Amount(days, "天", compact, future);
        if (elapsed.TotalHours >= 1) return Amount((int)elapsed.TotalHours, "小时", compact, future);
        if (elapsed.TotalMinutes >= 1) return Amount((int)elapsed.TotalMinutes, "分钟", compact, future);
        return Amount((int)elapsed.TotalSeconds, "秒", compact, future);
    }

    private static string Amount(int count, string unit, bool compact, bool future)
    {
        if (compact) return $"{count}{unit}";
        return (count, unit, future) switch
        {
            (1, "年", false) => "去年",
            (1, "年", true) => "明年",
            (1, "个月", false) => "上个月",
            (1, "个月", true) => "下个月",
            (1, "周", false) => "上周",
            (1, "周", true) => "下周",
            (1, "天", false) => "昨天",
            (1, "天", true) => "明天",
            (2, "天", false) => "前天",
            (2, "天", true) => "后天",
            _ => $"{count}{(unit == "秒" ? "秒钟" : unit)}{(future ? "后" : "前")}"
        };
    }
}
