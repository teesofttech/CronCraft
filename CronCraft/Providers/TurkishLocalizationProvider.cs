using System.Globalization;
using static CronCraft.Providers.CronPhrase;

namespace CronCraft.Providers;

internal sealed class TurkishLocalizationProvider : ICronLocalizationProvider
{
    internal static readonly TurkishLocalizationProvider Instance = new();
    internal static readonly DateTimeFormatInfo ClockFormat = DateTimeFormatInfo.ReadOnly(
        new DateTimeFormatInfo { AMDesignator = "ÖÖ", PMDesignator = "ÖS" });

    private static readonly string[] FullDays =
        ["Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi"];
    private static readonly string[] ShortDays = ["Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt"];
    private static readonly string[] SingleDays = ["P", "P", "S", "Ç", "P", "C", "C"];
    private static readonly string[] Months =
        ["Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"];
    private static readonly string[] Units =
        ["sıfır", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"];
    private static readonly string[] Tens =
        ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];
    private static readonly string[] TimeFormats = ["H:mm", "H:mm:ss", "H.mm", "H.mm.ss"];

    private const string ListConjunction = " ve ";

    private enum NounCase { Locative, Ablative, Dative }

    private TurkishLocalizationProvider()
    {
    }

    public string Language => "tr";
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
        1 => "ilk",
        2 => "ikinci",
        3 => "üçüncü",
        4 => "dördüncü",
        5 => "beşinci",
        _ => $"{number}."
    };

    public string FormatList(IReadOnlyList<string> values) =>
        string.Join(", ", values.Take(values.Count - 1)) + ListConjunction + values[^1];

    public string FormatRange(string start, string end)
    {
        if (TryReadNumber(start, out int first) && TryReadNumber(end, out int last))
            return $"{start}'{CaseSuffix(first, NounCase.Ablative)} {end}'{CaseSuffix(last, NounCase.Dative)} kadar";

        return $"{start} ile {end} arasında";
    }

    public string FormatOrdinalRange(string start, string end) =>
        $"{start}{OrdinalMarker(start)} günü ile {end}{OrdinalMarker(end)} günü arasında";

    public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => phrase switch
    {
        EveryDay => "Her gün",
        EveryMinute => "Her dakika",
        EverySecond => "Her saniye",
        EveryXSeconds => "{0} saniyede bir",
        AtSecondOfEveryMinute => "Her dakikanın {0}. saniyesinde",
        AtSecondsOfEveryMinute => IsRange(arguments[0]) ? "Her dakika {0}" : "Her dakika {0}de",
        AtSecond => "({0}. saniyede)",
        AtSeconds => "({0})",
        EverySecondDuringSchedule => "{0} başlayan bir dakika boyunca her saniye",
        EveryXSecondsDuringSchedule => "{0} başlayan bir dakika boyunca {1} saniyede bir",
        EveryHour => "Her saat",
        EveryHourOn => WeekdayContext(arguments[0], "{0}") + " her saat",
        EveryMonth => "Her ay",
        AtSystemReboot => "Sistem başlatıldığında",
        AtTime => "saat " + TimeWithCase(arguments[0], "{0}", NounCase.Locative),
        EveryXMinutes => "{0} dakikada bir",
        EveryXHours => "{0} saatte bir",
        EveryXHoursOn => WeekdayContext(arguments[1], "{1}") + " {0} saatte bir",
        EveryMonthOnDay => "Her ayın " + MonthDayContext(arguments[0], "{0}"),
        EveryYearOnMonthDay => "Her yıl {1} {0} tarihinde",
        EveryYearOnDates => "Her yıl {0} tarihlerinde",
        MonthAndDay => "{1} {0}",
        EveryDayInMonth => MonthContext(arguments[0], "{0}") + " her gün",
        EveryXMonths => "{0} ayda bir",
        OnDayAndWeek => "Her ayın " + MonthDayContext(arguments[0], "{0}") + " ve " + WeekdayContext(arguments[1], "{1}"),
        EveryDayOfWeek => WeekdayContext(arguments[0], "{0}"),
        EveryDayOfWeekRange => "{0} her gün",
        EveryDayOfWeekInMonth => MonthContext(arguments[1], "{1}") + " " + WeekdayContext(arguments[0], "{0}"),
        EveryXMonthsOnDay => "{0} ayda bir, ayın " + MonthDayContext(arguments[1], "{1}"),
        EveryHourFromTo => TimeRange(arguments) + " her saat",
        EveryMinuteFromTo => TimeRange(arguments) + " her dakika",
        EveryDayAtTimes => "Her gün saat " + TimeWithCase(arguments[0], "{0}", NounCase.Locative),
        AtTimesOnDays => WeekdayContext(arguments[1], "{1}") + " saat " + TimeWithCase(arguments[0], "{0}", NounCase.Locative),
        AtTimesOnDaysOfMonth => "Her ayın " + MonthDayContext(arguments[1], "{1}") + " saat " + TimeWithCase(arguments[0], "{0}", NounCase.Locative),
        TimePatternOnDays => WeekdayContext(arguments[1], "{1}") + " {0}",
        TimePatternOnDaysOfMonth => "Her ayın " + MonthDayContext(arguments[1], "{1}") + " {0}",
        EveryDayFromDayRange => "Her ayın {0} her gün",
        NthWeekdayOfMonth => "Her ayın {0} {1} günü",
        LastDayOfWeekInMonth => "Her ayın son {0} günü",
        LastWeekdayOfMonth => "Her ayın hafta içine denk gelen son gününde",
        LastDayOfMonth => "Her ayın son gününde",
        NearestWeekdayToDay => "Her ayın {0}" + OrdinalMarker(arguments[0] as string) + " gününe en yakın hafta içi gününde",
        InYears => TryReadNumber(arguments[0], out int year)
            ? "{0}'" + CaseSuffix(year, NounCase.Locative)
            : IsRange(arguments[0]) ? "{0}" : "{0} yıllarında",
        EveryXYears => "{0} yılda bir",
        EveryXYearsStartingIn => NumberWithCase(arguments[1], "{1}", NounCase.Ablative) + " itibaren {0} yılda bir",
        ScheduleWithYearConstraint => "{0} ({1})",
        YearValue => "{0}",
        SecondValue => "{0}. saniye",
        DayFieldValue => "gün değeri {0}",
        Days => "günler",
        _ => null
    };

    private static string WeekdayContext(object value, string placeholder) =>
        IsRange(value) ? placeholder : placeholder + " günleri";

    private static string MonthContext(object value, string placeholder) =>
        IsRange(value) ? placeholder : placeholder + (IsList(value) ? " aylarında" : " ayında");

    private static string MonthDayContext(object value, string placeholder)
    {
        if (IsRange(value))
            return placeholder;

        var text = value as string ?? string.Empty;
        int lastConjunction = text.LastIndexOf(ListConjunction, StringComparison.Ordinal);
        return lastConjunction < 0
            ? placeholder + OrdinalMarker(text) + " gününde"
            : placeholder + OrdinalMarker(text.AsSpan(lastConjunction + ListConjunction.Length)) + " günlerinde";
    }

    private static string OrdinalMarker(ReadOnlySpan<char> ordinal) =>
        int.TryParse(ordinal, NumberStyles.None, CultureInfo.InvariantCulture, out _) ? "." : "";

    private static bool IsRange(object value) => value is string text &&
        (text.EndsWith(" arasında", StringComparison.Ordinal) || text.EndsWith(" kadar", StringComparison.Ordinal));

    private static bool IsList(object value) => value is string text && text.Contains(ListConjunction, StringComparison.Ordinal);

    private static string TimeRange(IReadOnlyList<object> arguments) =>
        TryReadClockEnding(arguments[0], out int first) && TryReadClockEnding(arguments[1], out int last)
            ? "saat {0}'" + CaseSuffix(first, NounCase.Ablative) + " {1}'" + CaseSuffix(last, NounCase.Dative) + " kadar"
            : "saat {0} ile {1} arasında";

    private static string TimeWithCase(object value, string placeholder, NounCase nounCase) =>
        TryReadClockEnding(value, out int ending) ? placeholder + "'" + CaseSuffix(ending, nounCase) : placeholder;

    private static string NumberWithCase(object value, string placeholder, NounCase nounCase) =>
        TryReadNumber(value, out int number) ? placeholder + "'" + CaseSuffix(number, nounCase) : placeholder;

    private static bool TryReadNumber(object value, out int number) =>
        int.TryParse(value as string, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    private static bool TryReadClockEnding(object value, out int number)
    {
        number = 0;
        if (value is not string text)
            return false;

        // For a list or a prefixed 12-hour display, inflect the final clock value.
        var lastClock = text.AsSpan(text.LastIndexOf(' ') + 1);
        if (!TimeOnly.TryParseExact(lastClock, TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var clock))
            return false;

        // Trailing zeros are omitted when a clock value is spoken.
        number = clock.Second != 0 ? clock.Second : clock.Minute != 0 ? clock.Minute : clock.Hour;
        return true;
    }

    private static string CaseSuffix(int number, NounCase nounCase)
    {
        var spokenEnding = number switch
        {
            < 10 => Units[number],
            _ when number % 10 != 0 => Units[number % 10],
            _ when number % 100 != 0 => Tens[number % 100 / 10],
            _ when number % 1000 != 0 => "yüz",
            _ => "bin"
        };
        char vowel = spokenEnding.Last(c => "aeıioöuü".Contains(c));
        string harmony = "aıou".Contains(vowel) ? "a" : "e";
        if (nounCase == NounCase.Dative)
            return spokenEnding[^1] == vowel ? "y" + harmony : harmony;

        string consonant = "fstkçşhp".Contains(spokenEnding[^1]) ? "t" : "d";
        return consonant + harmony + (nounCase == NounCase.Ablative ? "n" : "");
    }
}
