using System.Globalization;
using static CronCraft.Providers.CronPhrase;

namespace CronCraft.Providers;

internal sealed class HindiLocalizationProvider : ICronLocalizationProvider
{
    internal static readonly HindiLocalizationProvider Instance = new();
    internal static readonly DateTimeFormatInfo ClockFormat = DateTimeFormatInfo.ReadOnly(
        new DateTimeFormatInfo { AMDesignator = "पूर्वाह्न", PMDesignator = "अपराह्न" });

    private static readonly string[] FullDays =
        ["रविवार", "सोमवार", "मंगलवार", "बुधवार", "गुरुवार", "शुक्रवार", "शनिवार"];
    private static readonly string[] ShortDays = ["रवि", "सोम", "मंगल", "बुध", "गुरु", "शुक्र", "शनि"];
    private static readonly string[] SingleDays = ["र", "सो", "मं", "बु", "गु", "शु", "श"];
    private static readonly string[] Months =
        ["जनवरी", "फ़रवरी", "मार्च", "अप्रैल", "मई", "जून", "जुलाई", "अगस्त", "सितंबर", "अक्टूबर", "नवंबर", "दिसंबर"];

    private HindiLocalizationProvider()
    {
    }

    public string Language => "hi";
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
        1 => "पहले",
        2 => "दूसरे",
        3 => "तीसरे",
        4 => "चौथे",
        5 => "पाँचवें",
        _ => FormatOrdinal(number) + "वें"
    };

    public string FormatList(IReadOnlyList<string> values) =>
        string.Join(", ", values.Take(values.Count - 1)) + " और " + values[^1];

    public string FormatRange(string start, string end) => $"{start} से {end} तक";
    public string FormatOrdinalRange(string start, string end) => $"{start} तारीख से {end} तारीख तक";

    public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => phrase switch
    {
        EveryDay => "हर दिन",
        EveryMinute => "हर मिनट",
        EverySecond => "हर सेकंड",
        EveryXSeconds => "हर {0} सेकंड में",
        AtSecondOfEveryMinute => "हर मिनट की शुरुआत के {0} सेकंड बाद",
        AtSecondsOfEveryMinute => "हर मिनट " + EndWithPostposition(arguments[0], "{0}", " पर"),
        AtSecond => "(मिनट की शुरुआत के {0} सेकंड बाद)",
        AtSeconds => "(" + EndWithPostposition(arguments[0], "{0}", " पर") + ")",
        EverySecondDuringSchedule => "{0}, उस मिनट में हर सेकंड",
        EveryXSecondsDuringSchedule => "{0}, उस मिनट में हर {1} सेकंड पर",
        EveryHour => "हर घंटे",
        EveryHourOn => WeekdayContext(arguments[0], "{0}") + " हर घंटे",
        EveryMonth => "हर महीने",
        AtSystemReboot => "सिस्टम के फिर से शुरू होने पर",
        AtTime => "{0} बजे",
        EveryXMinutes => "हर {0} मिनट में",
        EveryXHours => "हर {0} घंटे में",
        EveryXHoursOn => WeekdayContext(arguments[1], "{1}") + " हर {0} घंटे में",
        EveryMonthOnDay => "हर महीने की " + MonthDayContext(arguments[0], "{0}"),
        EveryYearOnMonthDay => "हर साल {1} {0} को",
        EveryYearOnDates => "हर साल {0} को",
        MonthAndDay => "{1} {0}",
        EveryDayInMonth => EndWithPostposition(arguments[0], "{0}", " में") + " हर दिन",
        EveryXMonths => "हर {0} महीने में",
        OnDayAndWeek => "हर महीने की " + MonthDayContext(arguments[0], "{0}") + " और " + WeekdayContext(arguments[1], "{1}"),
        EveryDayOfWeek => WeekdayContext(arguments[0], "{0}"),
        EveryDayOfWeekRange => "{0} हर दिन",
        EveryDayOfWeekInMonth => EndWithPostposition(arguments[1], "{1}", " में") + " " + WeekdayContext(arguments[0], "{0}"),
        EveryXMonthsOnDay => "हर {0} महीने में " + MonthDayContext(arguments[1], "{1}"),
        EveryHourFromTo => "{0} बजे से {1} बजे तक हर घंटे",
        EveryMinuteFromTo => "{0} बजे से {1} बजे तक हर मिनट",
        EveryDayAtTimes => "हर दिन {0} बजे",
        AtTimesOnDays => WeekdayContext(arguments[1], "{1}") + " {0} बजे",
        AtTimesOnDaysOfMonth => "हर महीने की " + MonthDayContext(arguments[1], "{1}") + " {0} बजे",
        TimePatternOnDays => WeekdayContext(arguments[1], "{1}") + " {0}",
        TimePatternOnDaysOfMonth => "हर महीने की " + MonthDayContext(arguments[1], "{1}") + " {0}",
        EveryDayFromDayRange => "हर महीने की {0} हर दिन",
        NthWeekdayOfMonth => "हर महीने के {0} {1} को",
        LastDayOfWeekInMonth => "हर महीने के आख़िरी {0} को",
        LastWeekdayOfMonth => "हर महीने के आख़िरी कार्यदिवस को",
        LastDayOfMonth => "हर महीने के आख़िरी दिन",
        NearestWeekdayToDay => "हर महीने की {0} तारीख के सबसे नज़दीकी कार्यदिवस पर",
        InYears => "साल " + EndWithPostposition(arguments[0], "{0}", " में"),
        EveryXYears => "हर {0} साल में",
        EveryXYearsStartingIn => "साल {1} से हर {0} साल में",
        ScheduleWithYearConstraint => "{1}, {0}",
        YearValue => "{0}",
        SecondValue => "{0} सेकंड",
        DayFieldValue => "सप्ताह के दिन का मान {0}",
        Days => "दिन",
        _ => null
    };

    private static string WeekdayContext(object value, string placeholder) =>
        IsRange(value) ? placeholder : (IsList(value) ? "हर सप्ताह " : "हर ") + placeholder + " को";

    private static string MonthDayContext(object value, string placeholder) =>
        IsRange(value) ? placeholder : placeholder + (IsList(value) ? " तारीखों को" : " तारीख को");

    private static string EndWithPostposition(object value, string placeholder, string postposition) =>
        IsRange(value) ? placeholder : placeholder + postposition;

    private static bool IsRange(object value) => value is string text &&
        text.Contains(" से ", StringComparison.Ordinal) && text.EndsWith(" तक", StringComparison.Ordinal);
    private static bool IsList(object value) => value is string text && text.Contains(" और ", StringComparison.Ordinal);
}
