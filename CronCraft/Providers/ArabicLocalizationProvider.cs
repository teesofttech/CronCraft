using System.Globalization;
using static CronCraft.Providers.CronPhrase;

namespace CronCraft.Providers;

internal sealed class ArabicLocalizationProvider : ICronLocalizationProvider
{
    internal static readonly ArabicLocalizationProvider Instance = new();
    internal static readonly DateTimeFormatInfo ClockFormat = DateTimeFormatInfo.ReadOnly(
        new DateTimeFormatInfo { AMDesignator = "ص", PMDesignator = "م" });

    private static readonly string[] FullDays =
        ["الأحد", "الاثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];
    private static readonly string[] ShortDays =
        ["أحد", "اثنين", "ثلاثاء", "أربعاء", "خميس", "جمعة", "سبت"];
    private static readonly string[] SingleDays = ["ح", "ن", "ث", "ر", "خ", "ج", "س"];
    private static readonly string[] Months =
        ["يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر"];

    private readonly record struct IntervalUnit(string Singular, string Dual, string Few, string? Many = null);

    private static readonly IntervalUnit Seconds = new("ثانية", "ثانيتين", "ثوانٍ");
    private static readonly IntervalUnit Minutes = new("دقيقة", "دقيقتين", "دقائق");
    private static readonly IntervalUnit Hours = new("ساعة", "ساعتين", "ساعات");
    private static readonly IntervalUnit MonthIntervals = new("شهر", "شهرين", "أشهر", "شهرًا");
    private static readonly IntervalUnit Years = new("سنة", "سنتين", "سنوات");

    private ArabicLocalizationProvider()
    {
    }

    public string Language => "ar";
    public string DefaultTimeFormat => "HH:mm";

    public string GetDayName(DayOfWeek day, CronDayNameFormat format) => format switch
    {
        CronDayNameFormat.Full => FullDays[(int)day],
        CronDayNameFormat.Single => SingleDays[(int)day],
        _ => ShortDays[(int)day]
    };

    public string GetMonthName(int month) => Months[month - 1];
    public string FormatOrdinal(int number) => number.ToString(CultureInfo.InvariantCulture);
    public string FormatOccurrence(int number) => number switch
    {
        1 => "الأول",
        2 => "الثاني",
        3 => "الثالث",
        4 => "الرابع",
        5 => "الخامس",
        _ => FormatOrdinal(number)
    };

    public string FormatList(IReadOnlyList<string> values) =>
        string.Join("، ", values.Take(values.Count - 1)) + " و" + values[^1];

    public string FormatRange(string start, string end) => $"من {start} إلى {end}";
    public string FormatOrdinalRange(string start, string end) => $"من اليوم {start} إلى اليوم {end}";

    public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => phrase switch
    {
        EveryDay => "كل يوم",
        EveryMinute => "كل دقيقة",
        EverySecond => "كل ثانية",
        EveryXSeconds => Interval(arguments[0], "{0}", Seconds),
        AtSecondOfEveryMinute => "عند الثانية {0} من كل دقيقة",
        AtSecondsOfEveryMinute => AtSecondsTemplate(arguments[0]) + " من كل دقيقة",
        AtSecond => "عند الثانية {0}",
        AtSeconds => AtSecondsTemplate(arguments[0]),
        EverySecondDuringSchedule => "{0}، كل ثانية خلال تلك الدقيقة",
        EveryXSecondsDuringSchedule => "{0}، " + Interval(arguments[1], "{1}", Seconds) + " خلال تلك الدقيقة",
        EveryHour => "كل ساعة",
        EveryHourOn => "كل ساعة " + WeekContext(arguments[0], "{0}"),
        EveryMonth => "كل شهر",
        AtSystemReboot => "عند بدء تشغيل النظام",
        AtTime => "عند الساعة {0}",
        EveryXMinutes => Interval(arguments[0], "{0}", Minutes),
        EveryXHours => Interval(arguments[0], "{0}", Hours),
        EveryXHoursOn => Interval(arguments[0], "{0}", Hours) + " " + WeekContext(arguments[1], "{1}"),
        EveryMonthOnDay => MonthDayContext(arguments[0], "{0}") + " من كل شهر",
        EveryYearOnMonthDay => "كل عام في {1} {0}",
        EveryYearOnDates => "كل عام في {0}",
        MonthAndDay => "{1} {0}",
        EveryDayInMonth => "كل يوم " + MonthContext(arguments[0], "{0}"),
        EveryXMonths => Interval(arguments[0], "{0}", MonthIntervals),
        OnDayAndWeek => MonthDayContext(arguments[0], "{0}") + " من كل شهر و" + WeekContext(arguments[1], "{1}"),
        EveryDayOfWeek => WeekContext(arguments[0], "{0}"),
        EveryDayOfWeekRange => "كل يوم {0}",
        EveryDayOfWeekInMonth => WeekContext(arguments[0], "{0}") + " " + MonthContext(arguments[1], "{1}"),
        EveryXMonthsOnDay => Interval(arguments[0], "{0}", MonthIntervals) + " " + MonthDayContext(arguments[1], "{1}"),
        EveryHourFromTo => "كل ساعة من الساعة {0} إلى الساعة {1}",
        EveryMinuteFromTo => "كل دقيقة من الساعة {0} إلى الساعة {1}",
        EveryDayAtTimes => "كل يوم عند الساعة {0}",
        AtTimesOnDays => WeekContext(arguments[1], "{1}") + " عند الساعة {0}",
        AtTimesOnDaysOfMonth => MonthDayContext(arguments[1], "{1}") + " من كل شهر عند الساعة {0}",
        TimePatternOnDays => WeekContext(arguments[1], "{1}") + "، {0}",
        TimePatternOnDaysOfMonth => MonthDayContext(arguments[1], "{1}") + " من كل شهر، {0}",
        EveryDayFromDayRange => "يوميًا {0} من كل شهر",
        NthWeekdayOfMonth => "في {1} {0} من كل شهر",
        LastDayOfWeekInMonth => "في آخر يوم {0} من كل شهر",
        LastWeekdayOfMonth => "في آخر يوم عمل من كل شهر",
        LastDayOfMonth => "في اليوم الأخير من كل شهر",
        NearestWeekdayToDay => "في أقرب يوم عمل إلى اليوم {0} من كل شهر",
        InYears => IsRange(arguments[0]) ? "{0}" : "في {0}",
        EveryXYears => Interval(arguments[0], "{0}", Years),
        EveryXYearsStartingIn => Interval(arguments[0], "{0}", Years) + " ابتداءً من عام {1}",
        ScheduleWithYearConstraint => "{0}، {1}",
        YearValue => "عام {0}",
        SecondValue => "الثانية {0}",
        DayFieldValue => "قيمة يوم الأسبوع {0}",
        Days => "الأيام",
        _ => null
    };

    private static string WeekContext(object value, string placeholder)
    {
        if (IsRange(value))
            return placeholder;

        return (IsList(value) ? "أيام " : "يوم ") + placeholder + " من كل أسبوع";
    }

    private static string MonthContext(object value, string placeholder) =>
        IsRange(value) ? placeholder : "في " + placeholder;

    private static string MonthDayContext(object value, string placeholder) =>
        IsRange(value) ? placeholder : (IsList(value) ? "في الأيام " : "في اليوم ") + placeholder;

    private static string AtSecondsTemplate(object value) => IsRange(value) ? "{0}" : "عند {0}";

    private static bool IsRange(object value) =>
        value is string text && text.StartsWith("من ", StringComparison.Ordinal);

    private static bool IsList(object value) =>
        value is string text && text.Contains(" و", StringComparison.Ordinal);

    private static string Interval(object value, string placeholder, IntervalUnit unit)
    {
        if (int.TryParse(value as string, NumberStyles.None, CultureInfo.InvariantCulture, out int count))
        {
            // After كل, the dual takes the oblique form. Counts ending in 03–10 use the plural.
            return count switch
            {
                1 => $"كل {unit.Singular}",
                2 => $"كل {unit.Dual}",
                _ when count % 100 is >= 3 and <= 10 => $"كل {placeholder} {unit.Few}",
                _ when count % 100 >= 11 => $"كل {placeholder} {unit.Many ?? unit.Singular}",
                _ => $"كل {placeholder} {unit.Singular}"
            };
        }

        return $"كل {placeholder} {unit.Singular}";
    }
}
