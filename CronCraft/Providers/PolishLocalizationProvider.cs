using System.Globalization;
using static CronCraft.Providers.CronPhrase;

namespace CronCraft.Providers;

internal sealed class PolishLocalizationProvider : ICronLocalizationProvider
{
    internal static readonly PolishLocalizationProvider Instance = new();
    internal static readonly DateTimeFormatInfo ClockFormat = DateTimeFormatInfo.ReadOnly(
        new DateTimeFormatInfo { AMDesignator = "przed południem", PMDesignator = "po południu" });

    private sealed record Weekday(
        string Name, string Genitive, string Accusative, string Short, string Single, bool Feminine);
    private sealed record Month(string Genitive, string LocativePhrase);
    private sealed record Ordinal(string Masculine, string Feminine);
    private readonly record struct IntervalUnit(string One, string Few, string Many);

    private const string SecondSuffix = ". sekundzie";
    private static readonly string[] ListSeparators = [", ", " i "];
    private static readonly Weekday[] Weekdays =
    [
        new("niedziela", "niedzieli", "niedzielę", "niedz.", "N", true),
        new("poniedziałek", "poniedziałku", "poniedziałek", "pon.", "P", false),
        new("wtorek", "wtorku", "wtorek", "wt.", "W", false),
        new("środa", "środy", "środę", "śr.", "Ś", true),
        new("czwartek", "czwartku", "czwartek", "czw.", "C", false),
        new("piątek", "piątku", "piątek", "pt.", "Ą", false),
        new("sobota", "soboty", "sobotę", "sob.", "S", true)
    ];

    private static readonly Month[] Months =
    [
        new("stycznia", "w styczniu"),
        new("lutego", "w lutym"),
        new("marca", "w marcu"),
        new("kwietnia", "w kwietniu"),
        new("maja", "w maju"),
        new("czerwca", "w czerwcu"),
        new("lipca", "w lipcu"),
        new("sierpnia", "w sierpniu"),
        new("września", "we wrześniu"),
        new("października", "w październiku"),
        new("listopada", "w listopadzie"),
        new("grudnia", "w grudniu")
    ];

    private static readonly Ordinal[] Occurrences =
    [
        new("pierwszy", "pierwszą"),
        new("drugi", "drugą"),
        new("trzeci", "trzecią"),
        new("czwarty", "czwartą"),
        new("piąty", "piątą")
    ];
    private static readonly Ordinal Last = new("ostatni", "ostatnią");

    private static readonly IntervalUnit Seconds = new("sekundę", "sekundy", "sekund");
    private static readonly IntervalUnit Minutes = new("minutę", "minuty", "minut");
    private static readonly IntervalUnit Hours = new("godzinę", "godziny", "godzin");
    private static readonly IntervalUnit MonthIntervals = new("miesiąc", "miesiące", "miesięcy");
    private static readonly IntervalUnit Years = new("rok", "lata", "lat");

    private PolishLocalizationProvider()
    {
    }

    public string Language => "pl";
    public string DefaultTimeFormat => "HH:mm";

    public string GetDayName(DayOfWeek day, CronDayNameFormat format) => format switch
    {
        CronDayNameFormat.Full => Weekdays[(int)day].Name,
        CronDayNameFormat.Single => Weekdays[(int)day].Single,
        _ => Weekdays[(int)day].Short
    };

    public string GetMonthName(int month) => Months[month - 1].Genitive;
    public string FormatOrdinal(int number) => number.ToString(CultureInfo.InvariantCulture);
    public string FormatOccurrence(int number) => number is >= 1 and <= 5
        ? Occurrences[number - 1].Masculine
        : FormatOrdinal(number) + ".";

    public string FormatList(IReadOnlyList<string> values) => JoinList(values);

    public string FormatRange(string start, string end)
    {
        if (start.EndsWith(SecondSuffix, StringComparison.Ordinal) && end.EndsWith(SecondSuffix, StringComparison.Ordinal))
            return $"od {start[..^SecondSuffix.Length]}. do {end[..^SecondSuffix.Length]}. sekundy";

        return $"od {WeekdayGenitive(start)} do {WeekdayGenitive(end)}";
    }

    public string FormatOrdinalRange(string start, string end) =>
        $"od {start}{OrdinalMarker(start)} do {end}{OrdinalMarker(end)} dnia";

    public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => phrase switch
    {
        EveryDay => "Codziennie",
        EveryMinute => "Co minutę",
        EverySecond => "Co sekundę",
        EveryXSeconds => "Co " + Interval(arguments[0], "{0}", Seconds),
        AtSecondOfEveryMinute => "W {0}. sekundzie każdej minuty",
        AtSecondsOfEveryMinute => "Co minutę " + SecondsContext(arguments[0]),
        AtSecond => "(w {0}. sekundzie)",
        AtSeconds => "(" + SecondsContext(arguments[0]) + ")",
        EverySecondDuringSchedule => "{0}, co sekundę w tej minucie",
        EveryXSecondsDuringSchedule => "{0}, co " + Interval(arguments[1], "{1}", Seconds) + " w tej minucie",
        EveryHour => "Co godzinę",
        EveryHourOn => "Co godzinę " + WeekdayContext(arguments[0], "{0}"),
        EveryMonth => "Co miesiąc",
        AtSystemReboot => "Przy ponownym uruchomieniu systemu",
        AtTime => "o {0}",
        EveryXMinutes => "Co " + Interval(arguments[0], "{0}", Minutes),
        EveryXHours => "Co " + Interval(arguments[0], "{0}", Hours),
        EveryXHoursOn => "Co " + Interval(arguments[0], "{0}", Hours) + " " + WeekdayContext(arguments[1], "{1}"),
        EveryMonthOnDay => MonthDayContext(arguments[0], "{0}") + " każdego miesiąca",
        EveryYearOnMonthDay => "Co roku {1} {0}",
        EveryYearOnDates => "Co roku {0}",
        MonthAndDay => "{1} {0}",
        EveryDayInMonth => "Codziennie " + MonthContext(arguments[0], "{0}"),
        EveryXMonths => "Co " + Interval(arguments[0], "{0}", MonthIntervals),
        OnDayAndWeek => MonthDayContext(arguments[0], "{0}") + " każdego miesiąca i co tydzień " + WeekdayContext(arguments[1], "{1}"),
        EveryDayOfWeek => "Co tydzień " + WeekdayContext(arguments[0], "{0}"),
        EveryDayOfWeekRange => "Codziennie " + WeekdayContext(arguments[0], "{0}"),
        EveryDayOfWeekInMonth => "Co tydzień " + WeekdayContext(arguments[0], "{0}") + " " + MonthContext(arguments[1], "{1}"),
        EveryXMonthsOnDay => "Co " + Interval(arguments[0], "{0}", MonthIntervals) + ", " + MonthDayContext(arguments[1], "{1}"),
        EveryHourFromTo => "Co godzinę od {0} do {1}",
        EveryMinuteFromTo => "Co minutę od {0} do {1}",
        EveryDayAtTimes => "Codziennie o {0}",
        AtTimesOnDays => "Co tydzień " + WeekdayContext(arguments[1], "{1}") + " o {0}",
        AtTimesOnDaysOfMonth => MonthDayContext(arguments[1], "{1}") + " każdego miesiąca o {0}",
        TimePatternOnDays => "{0} " + WeekdayContext(arguments[1], "{1}"),
        TimePatternOnDaysOfMonth => "{0}, " + MonthDayContext(arguments[1], "{1}") + " każdego miesiąca",
        EveryDayFromDayRange => "Codziennie " + MonthDayContext(arguments[0], "{0}") + " każdego miesiąca",
        NthWeekdayOfMonth => MonthWeekday(
            arguments[1], "{1}",
            Occurrences.FirstOrDefault(ordinal => ordinal.Masculine == arguments[0] as string),
            "W {0} dzień „{1}” każdego miesiąca"),
        LastDayOfWeekInMonth => MonthWeekday(arguments[0], "{0}", Last, "W ostatni dzień „{0}” każdego miesiąca"),
        LastWeekdayOfMonth => "W ostatni dzień roboczy miesiąca",
        LastDayOfMonth => "Ostatniego dnia miesiąca",
        NearestWeekdayToDay => "W dzień roboczy najbliższy {0}" + OrdinalMarker(arguments[0] as string) + " dniowi miesiąca",
        InYears => ContextTemplate(arguments[0], "w {0}", part => "w " + part),
        EveryXYears => "co " + Interval(arguments[0], "{0}", Years),
        EveryXYearsStartingIn => "co " + Interval(arguments[0], "{0}", Years) + " od {1} r.",
        ScheduleWithYearConstraint => "{0} ({1})",
        YearValue => "{0} r.",
        SecondValue => "{0}" + SecondSuffix,
        DayFieldValue => "wartość dnia tygodnia {0}",
        Days => "dni tygodnia",
        _ => null
    };

    private static Weekday? FindWeekday(string? name) =>
        Array.Find(Weekdays, day => day.Name == name || day.Short == name || day.Single == name);

    private static string WeekdayGenitive(string value)
    {
        var day = FindWeekday(value);
        return day?.Name == value ? day.Genitive : value;
    }

    private static string? RenderWeekday(string value)
    {
        var day = FindWeekday(value);
        if (day is null)
            return null;

        string preposition = day.Name == "wtorek" ? "we" : "w";
        return $"{preposition} {(day.Name == value ? day.Accusative : value)}";
    }

    private static string WeekdayContext(object value, string placeholder) =>
        ContextTemplate(value, "w " + placeholder, RenderWeekday);

    private static string MonthContext(object value, string placeholder) =>
        ContextTemplate(value, "w " + placeholder, part => Array.Find(Months, month => month.Genitive == part)?.LocativePhrase);

    private static string SecondsContext(object value) =>
        ContextTemplate(value, "w {0}", part => "w " + part);

    private static string MonthDayContext(object value, string placeholder)
    {
        if (value is not string text)
            return placeholder + " dnia";

        var parts = text.Split(ListSeparators, StringSplitOptions.None);
        bool hasRange = parts.Any(IsRange);
        for (int i = 0; i < parts.Length; i++)
        {
            if (!IsRange(parts[i]))
                parts[i] += OrdinalMarker(parts[i]) + (hasRange ? " dnia" : "");
        }

        return EscapeFormat(JoinList(parts)) + (hasRange ? "" : " dnia");
    }

    private static string MonthWeekday(object value, string placeholder, Ordinal? ordinal, string fallback)
    {
        var day = FindWeekday(value as string);
        if (day is null || ordinal is null)
            return fallback;

        string dayName = day.Name == value as string ? day.Accusative : placeholder;
        return $"W {(day.Feminine ? ordinal.Feminine : ordinal.Masculine)} {dayName} każdego miesiąca";
    }

    private static string ContextTemplate(object value, string fallback, Func<string, string?> renderPart)
    {
        if (value is not string text)
            return fallback;

        var parts = text.Split(ListSeparators, StringSplitOptions.None);
        for (int i = 0; i < parts.Length; i++)
        {
            if (IsRange(parts[i]))
                continue;

            if (renderPart(parts[i]) is not { } rendered)
                return fallback;

            parts[i] = rendered;
        }

        return EscapeFormat(JoinList(parts));
    }

    private static bool IsRange(string value) => value.StartsWith("od ", StringComparison.Ordinal)
        && value.Contains(" do ", StringComparison.Ordinal);

    private static string EscapeFormat(string value) =>
        value.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal);

    private static string JoinList(IReadOnlyList<string> values) => values.Count == 1
        ? values[0]
        : string.Join(", ", values.Take(values.Count - 1)) + " i " + values[^1];

    private static string OrdinalMarker(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _) ? "." : "";

    private static string Interval(object value, string placeholder, IntervalUnit unit)
    {
        if (int.TryParse(value as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
        {
            if (count == 1)
                return unit.One;

            if (count % 10 is >= 2 and <= 4 && count % 100 is not (>= 12 and <= 14))
                return $"{placeholder} {unit.Few}";
        }

        return $"{placeholder} {unit.Many}";
    }
}
