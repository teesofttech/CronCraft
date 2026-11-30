using System.Globalization;
using static CronCraft.Providers.CronPhrase;

namespace CronCraft.Providers;

internal sealed class RussianLocalizationProvider : ICronLocalizationProvider
{
    internal static readonly RussianLocalizationProvider Instance = new();
    internal static readonly DateTimeFormatInfo ClockFormat = DateTimeFormatInfo.ReadOnly(
        new DateTimeFormatInfo { AMDesignator = "дп", PMDesignator = "пп" });

    private enum Gender { Masculine, Feminine, Neuter }

    private sealed record Weekday(
        string Name, string Genitive, string Accusative, string Short, string Single, Gender Gender);
    private sealed record Month(string Name, string Genitive, string Prepositional);
    private sealed record Ordinal(string Masculine, string Feminine, string Neuter)
    {
        public string For(Gender gender) => gender switch
        {
            Gender.Feminine => Feminine,
            Gender.Neuter => Neuter,
            _ => Masculine
        };
    }

    private readonly record struct IntervalUnit(string Every, string One, string Few, string Many);

    private const string SecondSuffix = "-й секунде";
    private static readonly string[] ListSeparators = [", ", " и "];
    private static readonly Weekday[] Weekdays =
    [
        new("воскресенье", "воскресенья", "воскресенье", "вс", "В", Gender.Neuter),
        new("понедельник", "понедельника", "понедельник", "пн", "П", Gender.Masculine),
        new("вторник", "вторника", "вторник", "вт", "Т", Gender.Masculine),
        new("среда", "среды", "среду", "ср", "С", Gender.Feminine),
        new("четверг", "четверга", "четверг", "чт", "Ч", Gender.Masculine),
        new("пятница", "пятницы", "пятницу", "пт", "Я", Gender.Feminine),
        new("суббота", "субботы", "субботу", "сб", "Б", Gender.Feminine)
    ];
    private static readonly Month[] Months =
    [
        new("январь", "января", "январе"),
        new("февраль", "февраля", "феврале"),
        new("март", "марта", "марте"),
        new("апрель", "апреля", "апреле"),
        new("май", "мая", "мае"),
        new("июнь", "июня", "июне"),
        new("июль", "июля", "июле"),
        new("август", "августа", "августе"),
        new("сентябрь", "сентября", "сентябре"),
        new("октябрь", "октября", "октябре"),
        new("ноябрь", "ноября", "ноябре"),
        new("декабрь", "декабря", "декабре")
    ];
    private static readonly Ordinal[] Occurrences =
    [
        new("первый", "первую", "первое"),
        new("второй", "вторую", "второе"),
        new("третий", "третью", "третье"),
        new("четвёртый", "четвёртую", "четвёртое"),
        new("пятый", "пятую", "пятое")
    ];
    private static readonly Ordinal Last = new("последний", "последнюю", "последнее");

    private static readonly IntervalUnit Seconds = new("каждую секунду", "секунду", "секунды", "секунд");
    private static readonly IntervalUnit Minutes = new("каждую минуту", "минуту", "минуты", "минут");
    private static readonly IntervalUnit Hours = new("каждый час", "час", "часа", "часов");
    private static readonly IntervalUnit MonthIntervals = new("каждый месяц", "месяц", "месяца", "месяцев");
    private static readonly IntervalUnit Years = new("каждый год", "год", "года", "лет");

    private RussianLocalizationProvider()
    {
    }

    public string Language => "ru";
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
        : FormatOrdinal(number) + "-й";

    public string FormatList(IReadOnlyList<string> values) => JoinList(values);

    public string FormatRange(string start, string end)
    {
        if (start.EndsWith(SecondSuffix, StringComparison.Ordinal) && end.EndsWith(SecondSuffix, StringComparison.Ordinal))
            return $"с {start[..^SecondSuffix.Length]}-й по {end[..^SecondSuffix.Length]}-ю секунду";

        var firstDay = FindWeekday(start);
        var lastDay = FindWeekday(end);
        var first = firstDay?.Name == start ? firstDay.Genitive : start;
        var last = lastDay?.Name == end ? lastDay.Accusative : FindMonth(end)?.Name ?? end;
        var preposition = firstDay?.Name is "вторник" or "среда" ? "со" : "с";
        return $"{preposition} {first} по {last}";
    }

    public string FormatOrdinalRange(string start, string end) => $"с {start} по {end} число";

    public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => phrase switch
    {
        EveryDay => "Ежедневно",
        EveryMinute => Capitalize(Minutes.Every),
        EverySecond => Capitalize(Seconds.Every),
        EveryXSeconds => Capitalize(Interval(arguments[0], "{0}", Seconds)),
        AtSecondOfEveryMinute => "На {0}-й секунде каждой минуты",
        AtSecondsOfEveryMinute => "Каждую минуту " + SecondsContext(arguments[0]),
        AtSecond => "(на {0}-й секунде)",
        AtSeconds => "(" + SecondsContext(arguments[0]) + ")",
        EverySecondDuringSchedule => "{0}, каждую секунду в течение этой минуты",
        EveryXSecondsDuringSchedule => "{0}, " + Interval(arguments[1], "{1}", Seconds) + " в течение этой минуты",
        EveryHour => Capitalize(Hours.Every),
        EveryHourOn => "Каждый час " + WeekdayContext(arguments[0], "{0}"),
        EveryMonth => Capitalize(MonthIntervals.Every),
        AtSystemReboot => "При перезагрузке системы",
        AtTime => "в {0}",
        EveryXMinutes => Capitalize(Interval(arguments[0], "{0}", Minutes)),
        EveryXHours => Capitalize(Interval(arguments[0], "{0}", Hours)),
        EveryXHoursOn => Capitalize(Interval(arguments[0], "{0}", Hours)) + " " + WeekdayContext(arguments[1], "{1}"),
        EveryMonthOnDay => "Ежемесячно " + MonthDayContext(arguments[0], "{0}"),
        EveryYearOnMonthDay => "Ежегодно {1} {0}",
        EveryYearOnDates => "Ежегодно {0}",
        MonthAndDay => "{1} {0}",
        EveryDayInMonth => "Ежедневно " + MonthContext(arguments[0], "{0}"),
        EveryXMonths => Capitalize(Interval(arguments[0], "{0}", MonthIntervals)),
        OnDayAndWeek => "Ежемесячно " + MonthDayContext(arguments[0], "{0}") + " и еженедельно " + WeekdayContext(arguments[1], "{1}"),
        EveryDayOfWeek => "Еженедельно " + WeekdayContext(arguments[0], "{0}"),
        EveryDayOfWeekRange => "Ежедневно " + WeekdayContext(arguments[0], "{0}"),
        EveryDayOfWeekInMonth => "Еженедельно " + WeekdayContext(arguments[0], "{0}") + " " + MonthContext(arguments[1], "{1}"),
        EveryXMonthsOnDay => Capitalize(Interval(arguments[0], "{0}", MonthIntervals)) + ", " + MonthDayContext(arguments[1], "{1}"),
        EveryHourFromTo => "Каждый час с {0} до {1}",
        EveryMinuteFromTo => "Каждую минуту с {0} до {1}",
        EveryDayAtTimes => "Ежедневно в {0}",
        AtTimesOnDays => "Еженедельно " + WeekdayContext(arguments[1], "{1}") + " в {0}",
        AtTimesOnDaysOfMonth => "Ежемесячно " + MonthDayContext(arguments[1], "{1}") + " в {0}",
        TimePatternOnDays => "Еженедельно " + WeekdayContext(arguments[1], "{1}") + ": {0}",
        TimePatternOnDaysOfMonth => "Ежемесячно " + MonthDayContext(arguments[1], "{1}") + ": {0}",
        EveryDayFromDayRange => "Ежемесячно " + MonthDayContext(arguments[0], "{0}"),
        NthWeekdayOfMonth => MonthWeekday(
            arguments[1],
            "{1}",
            Occurrences.FirstOrDefault(value => value.Masculine == arguments[0] as string),
            "В {0} по счёту день «{1}» каждого месяца"),
        LastDayOfWeekInMonth => MonthWeekday(arguments[0], "{0}", Last, "В последний день «{0}» каждого месяца"),
        LastWeekdayOfMonth => "В последний будний день месяца",
        LastDayOfMonth => "В последний день месяца",
        NearestWeekdayToDay => "В ближайший к {0}-му числу будний день месяца",
        InYears => ContextTemplate(arguments[0], "{0}", "в ", part => "в " + part),
        EveryXYears => Interval(arguments[0], "{0}", Years),
        EveryXYearsStartingIn => Interval(arguments[0], "{0}", Years) + ", начиная с {1} года",
        ScheduleWithYearConstraint => "{0} ({1})",
        YearValue => "{0} г.",
        SecondValue => "{0}" + SecondSuffix,
        DayFieldValue => "значение дня недели {0}",
        Days => "дни недели",
        _ => null
    };

    private static Weekday? FindWeekday(string? name) =>
        Array.Find(Weekdays, day => day.Name == name || day.Short == name || day.Single == name);

    private static Month? FindMonth(string genitive) => Array.Find(Months, month => month.Genitive == genitive);

    private static string? RenderWeekday(string part)
    {
        var day = FindWeekday(part);
        if (day is null)
            return null;

        string preposition = day.Name == "вторник" ? "во" : "в";
        return $"{preposition} {(day.Name == part ? day.Accusative : part)}";
    }

    private static string WeekdayContext(object value, string placeholder) =>
        ContextTemplate(value, placeholder, "в ", RenderWeekday);

    private static string MonthContext(object value, string placeholder) =>
        ContextTemplate(value, placeholder, "в течение ", part =>
            FindMonth(part) is { } month ? "в " + month.Prepositional : null);

    private static string SecondsContext(object value) =>
        ContextTemplate(value, "{0}", "на ", part => "на " + part);

    private static string MonthDayContext(object value, string placeholder)
    {
        if (value is not string text || !text.Contains(" по ", StringComparison.Ordinal))
            return placeholder + " числа";

        return ContextTemplate(value, placeholder, "", part => part + " числа");
    }

    private static string MonthWeekday(object value, string placeholder, Ordinal? ordinal, string fallback)
    {
        var day = FindWeekday(value as string);
        if (day is null || ordinal is null)
            return fallback;

        string preposition = ordinal.Masculine == "второй" ? "Во" : "В";
        string dayName = day.Name == value as string ? day.Accusative : placeholder;
        return $"{preposition} {ordinal.For(day.Gender)} {dayName} каждого месяца";
    }

    private static string ContextTemplate(
        object value, string placeholder, string prefix, Func<string, string?> renderPart)
    {
        if (value is not string text)
            return prefix + placeholder;

        var parts = text.Split(ListSeparators, StringSplitOptions.None);
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].StartsWith("с ", StringComparison.Ordinal) || parts[i].StartsWith("со ", StringComparison.Ordinal))
                continue;

            if (renderPart(parts[i]) is not { } rendered)
                return prefix + placeholder;

            parts[i] = rendered;
        }

        // These values become literal text in the composite template.
        return JoinList(parts).Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal);
    }

    private static string JoinList(IReadOnlyList<string> values) => values.Count == 1
        ? values[0]
        : string.Join(", ", values.Take(values.Count - 1)) + " и " + values[^1];

    private static string Interval(object value, string placeholder, IntervalUnit unit)
    {
        if (!int.TryParse(value as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
            return $"раз в {placeholder} {unit.Many}";

        if (count == 1)
            return unit.Every;

        string form = (count % 100, count % 10) switch
        {
            ( >= 11 and <= 14, _) => unit.Many,
            (_, 1) => unit.One,
            (_, >= 2 and <= 4) => unit.Few,
            _ => unit.Many
        };
        return $"раз в {placeholder} {form}";
    }

    private static string Capitalize(string value) => char.ToUpperInvariant(value[0]) + value[1..];
}
