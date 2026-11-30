using CronCraft.Exceptions;
using CronCraft.Models;
using CronCraft.Providers;
using System.Text.RegularExpressions;
using static CronCraft.Providers.CronPhrase;

namespace CronCraft.Extensions;

public static class CronHelper
{
    private readonly record struct ScheduleLocalization(
        string Language,
        IReadOnlyDictionary<CronPhrase, string> Templates,
        string DefaultTimeFormat,
        ICronLocalizationProvider? Provider)
    {
        public string Phrase(CronPhrase phrase, params object[] args)
        {
            string? template = Provider?.GetPhrase(phrase, Array.AsReadOnly(args));
            if (template is null)
            {
                var fallback = phrase switch
                {
                    ScheduleWithYearConstraint => "{0} {1}",
                    YearValue or SecondValue => "{0}",
                    DayFieldValue => "Day {0}",
                    Days => "days",
                    _ => Templates[phrase]
                };
                return string.Format(fallback, args);
            }

            try
            {
                return string.Format(template, args);
            }
            catch (FormatException ex)
            {
                throw new ArgumentException(
                    $"The localization template for '{phrase}' is invalid.",
                    nameof(CronSettings.LocalizationProvider),
                    ex);
            }
        }
    }

    private readonly record struct ParsedCronFields(
        string? Second,
        string Minute,
        string Hour,
        string DayOfMonth,
        string Month,
        string DayOfWeek,
        string? Year)
    {
        public bool IsQuartz => Second is not null;
    }

    private static readonly Regex NamedValuePattern = new(
        "[A-Za-z]+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly IReadOnlyDictionary<string, string> NamedWeekdays =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["SUN"] = "0",
            ["MON"] = "1",
            ["TUE"] = "2",
            ["WED"] = "3",
            ["THU"] = "4",
            ["FRI"] = "5",
            ["SAT"] = "6"
        };

    private static readonly IReadOnlyDictionary<string, string> NamedMonths =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["JAN"] = "1",
            ["FEB"] = "2",
            ["MAR"] = "3",
            ["APR"] = "4",
            ["MAY"] = "5",
            ["JUN"] = "6",
            ["JUL"] = "7",
            ["AUG"] = "8",
            ["SEP"] = "9",
            ["OCT"] = "10",
            ["NOV"] = "11",
            ["DEC"] = "12"
        };

    private static readonly IReadOnlyDictionary<string, string> CronAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["@hourly"] = "0 * * * *",
            ["@daily"] = "0 0 * * *",
            ["@weekly"] = "0 0 * * 0",
            ["@monthly"] = "0 0 1 * *",
            ["@yearly"] = "0 0 1 1 *"
        };

    /// <summary>
    /// Converts a cron expression to a human-readable format based on language and settings.
    /// </summary>
    /// <param name="cronExpression">The cron expression to convert.</param>
    /// <param name="settings">The settings controlling language, day-name format, and timezone.</param>
    /// <param name="timeZone">
    /// Optional timezone to convert UTC times into. When supplied, this overrides
    /// <see cref="CronSettings.TimeZone"/>.
    /// </param>
    /// <returns>A human-readable description of the cron schedule.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="cronExpression"/> is null or empty.</exception>
    /// <exception cref="InvalidCronExpressionException">Thrown when <paramref name="cronExpression"/> is malformed.</exception>
    /// <exception cref="TimeZoneNotFoundException">
    /// Thrown when <see cref="CronSettings.TimeZone"/> does not identify a system timezone.
    /// </exception>
    public static string ToHumanReadable(this string cronExpression, CronSettings settings, TimeZoneInfo? timeZone = null)
    {
        if (string.IsNullOrWhiteSpace(cronExpression))
            throw new ArgumentException("Cron expression must not be null or empty.", nameof(cronExpression));

        if (settings.Language is null)
            throw new ArgumentException("Language must not be null.", nameof(CronSettings.Language));

        timeZone ??= ResolveTimeZone(settings.TimeZone);

        var language = settings.Language.ToLowerInvariant();
        var (templates, defaultTimeFormat) = language switch
        {
            "es" => (SpanishPhrases, "hh:mm tt"),
            "fr" => (FrenchPhrases, "hh:mm tt"),
            "de" => (GermanPhrases, "HH:mm"),
            "pt" => (PortuguesePhrases, "HH:mm"),
            "it" => (ItalianPhrases, "HH:mm"),
            "nl" => (DutchPhrases, "HH:mm"),
            "zh" => (ChinesePhrases, "HH:mm"),
            "ja" => (JapanesePhrases, "HH:mm"),
            _ => (EnglishPhrases, "hh:mm tt")
        };
        var localization = new ScheduleLocalization(
            language, templates, defaultTimeFormat, BuiltInLocalization.Resolve(settings));
        return BuildHumanReadable(cronExpression, settings, timeZone, localization);
    }

    /// <summary>
    /// Attempts to convert a cron expression without throwing for invalid input.
    /// </summary>
    /// <param name="cronExpression">The cron expression to convert.</param>
    /// <param name="settings">The settings controlling localization and formatting.</param>
    /// <param name="description">The human-readable description when conversion succeeds.</param>
    /// <param name="error">Structured failure details when conversion fails.</param>
    /// <param name="timeZone">
    /// Optional timezone to convert UTC times into. When supplied, this overrides
    /// <see cref="CronSettings.TimeZone"/>.
    /// </param>
    /// <returns><see langword="true"/> when conversion succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool TryToHumanReadable(
        this string? cronExpression,
        CronSettings settings,
        out string? description,
        out CronValidationError? error,
        TimeZoneInfo? timeZone = null)
    {
        description = null;

        if (cronExpression is null)
        {
            error = new CronValidationError(
                CronValidationErrorCodes.NullExpression,
                "Cron expression must not be null.",
                "expression");
            return false;
        }

        if (string.IsNullOrWhiteSpace(cronExpression))
        {
            error = new CronValidationError(
                CronValidationErrorCodes.EmptyExpression,
                "Cron expression must not be empty or whitespace.",
                "expression",
                cronExpression);
            return false;
        }

        if (settings is null)
        {
            error = new CronValidationError(
                CronValidationErrorCodes.InvalidSettings,
                "Cron settings must not be null.",
                "settings");
            return false;
        }

        try
        {
            description = cronExpression.ToHumanReadable(settings, timeZone);
            error = null;
            return true;
        }
        catch (InvalidCronExpressionException ex)
        {
            error = ex.ValidationError;
        }
        catch (TimeZoneNotFoundException ex)
        {
            error = CreateTimeZoneError(settings.TimeZone, ex.Message);
        }
        catch (InvalidTimeZoneException ex)
        {
            error = CreateTimeZoneError(settings.TimeZone, ex.Message);
        }
        catch (FormatException ex)
        {
            error = new CronValidationError(
                CronValidationErrorCodes.InvalidSettings,
                ex.Message,
                nameof(CronSettings.TimeFormat),
                settings.TimeFormat);
        }
        catch (ArgumentException ex) when (ex.ParamName == "id")
        {
            error = CreateTimeZoneError(settings.TimeZone, ex.Message);
        }
        catch (ArgumentException ex) when (ex.ParamName == nameof(CronSettings.Language))
        {
            error = new CronValidationError(
                CronValidationErrorCodes.InvalidSettings,
                ex.Message,
                nameof(CronSettings.Language),
                settings.Language);
        }
        catch (ArgumentException ex) when (ex.ParamName == nameof(CronSettings.LocalizationProvider))
        {
            error = new CronValidationError(
                CronValidationErrorCodes.InvalidSettings,
                ex.Message,
                nameof(CronSettings.LocalizationProvider),
                settings.Language);
        }
        catch (ArgumentException ex)
        {
            error = new CronValidationError(
                CronValidationErrorCodes.InvalidSettings,
                ex.Message,
                "settings");
        }

        return false;
    }

    /// <summary>
    /// Attempts to validate a cron expression without creating an exception for invalid input.
    /// </summary>
    /// <param name="cronExpression">The cron expression to validate.</param>
    /// <param name="error">Structured failure details when validation fails.</param>
    /// <param name="settings">Optional settings used for timezone and custom mapping validation.</param>
    /// <param name="timeZone">Optional timezone override.</param>
    /// <returns><see langword="true"/> when the expression and settings are valid.</returns>
    public static bool TryValidate(
        this string? cronExpression,
        out CronValidationError? error,
        CronSettings? settings = null,
        TimeZoneInfo? timeZone = null)
    {
        return TryToHumanReadable(
            cronExpression,
            settings ?? new CronSettings(),
            out _,
            out error,
            timeZone);
    }

    /// <summary>
    /// Returns whether a cron expression can be converted with the supplied settings.
    /// </summary>
    /// <param name="cronExpression">The cron expression to validate.</param>
    /// <param name="settings">Optional settings used for timezone and custom mapping validation.</param>
    /// <param name="timeZone">Optional timezone override.</param>
    /// <returns><see langword="true"/> when the expression and settings are valid.</returns>
    public static bool IsValid(
        this string? cronExpression,
        CronSettings? settings = null,
        TimeZoneInfo? timeZone = null)
    {
        return TryValidate(cronExpression, out _, settings, timeZone);
    }

    private static CronValidationError CreateTimeZoneError(string? timeZoneId, string message) =>
        new(
            CronValidationErrorCodes.InvalidTimeZone,
            message,
            nameof(CronSettings.TimeZone),
            timeZoneId);

    private static readonly IReadOnlyDictionary<CronPhrase, string> EnglishPhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "Every day",
            [CronPhrase.EveryMinute] = "Every minute",
            [CronPhrase.EverySecond] = "Every second",
            [CronPhrase.EveryXSeconds] = "Every {0} seconds",
            [CronPhrase.AtSecondOfEveryMinute] = "At second {0} of every minute",
            [CronPhrase.AtSecondsOfEveryMinute] = "At seconds {0} of every minute",
            [CronPhrase.AtSecond] = "at second {0}",
            [CronPhrase.AtSeconds] = "at seconds {0}",
            [CronPhrase.EverySecondDuringSchedule] = "{0}, every second during that scheduled minute",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}, every {1} seconds during that scheduled minute",
            [CronPhrase.EveryHour] = "Every hour",
            [CronPhrase.EveryHourOn] = "Every hour on {0}",
            [CronPhrase.EveryMonth] = "Every month",
            [CronPhrase.AtSystemReboot] = "At system reboot",
            [CronPhrase.AtTime] = "at {0}",
            [CronPhrase.EveryXMinutes] = "Every {0} minutes",
            [CronPhrase.EveryXHours] = "Every {0} hours",
            [CronPhrase.EveryXHoursOn] = "Every {0} hours on {1}",
            [CronPhrase.EveryMonthOnDay] = "Every month on the {0}",
            [CronPhrase.EveryYearOnMonthDay] = "Every year on {0} {1}",
            [CronPhrase.EveryYearOnDates] = "Every year on {0}",
            [CronPhrase.MonthAndDay] = "{0} {1}",
            [CronPhrase.EveryDayInMonth] = "Every day in {0}",
            [CronPhrase.EveryXMonths] = "Every {0} months",
            [CronPhrase.OnDayAndWeek] = "On {0} and {1}",
            [CronPhrase.EveryDayOfWeek] = "Every {0}",
            [CronPhrase.EveryDayOfWeekRange] = "Every {0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "Every {0} in {1}",
            [CronPhrase.EveryXMonthsOnDay] = "Every {0} months on the {1}",
            [CronPhrase.EveryHourFromTo] = "Every hour from {0} to {1}",
            [CronPhrase.EveryMinuteFromTo] = "Every minute from {0} to {1}",
            [CronPhrase.EveryDayAtTimes] = "Every day at {0}",
            [CronPhrase.AtTimesOnDays] = "At {0} on {1}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "At {0} on the {1} of every month",
            [CronPhrase.TimePatternOnDays] = "{0} on {1}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "{0} on the {1} of every month",
            [CronPhrase.EveryDayFromDayRange] = "Every day from the {0}",
            [CronPhrase.NthWeekdayOfMonth] = "Every {0} {1} of the month",
            [CronPhrase.LastDayOfWeekInMonth] = "Last {0} of the month",
            [CronPhrase.LastWeekdayOfMonth] = "Last weekday of the month",
            [CronPhrase.LastDayOfMonth] = "Last day of the month",
            [CronPhrase.NearestWeekdayToDay] = "Nearest weekday to the {0} of the month",
            [CronPhrase.InYears] = "in {0}",
            [CronPhrase.EveryXYears] = "every {0} years",
            [CronPhrase.EveryXYearsStartingIn] = "every {0} years starting in {1}",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> SpanishPhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "Cada día",
            [CronPhrase.EveryMinute] = "Cada minuto",
            [CronPhrase.EverySecond] = "Cada segundo",
            [CronPhrase.EveryXSeconds] = "Cada {0} segundos",
            [CronPhrase.AtSecondOfEveryMinute] = "En el segundo {0} de cada minuto",
            [CronPhrase.AtSecondsOfEveryMinute] = "En los segundos {0} de cada minuto",
            [CronPhrase.AtSecond] = "en el segundo {0}",
            [CronPhrase.AtSeconds] = "en los segundos {0}",
            [CronPhrase.EverySecondDuringSchedule] = "{0}, cada segundo durante ese minuto programado",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}, cada {1} segundos durante ese minuto programado",
            [CronPhrase.EveryHour] = "Cada hora",
            [CronPhrase.EveryHourOn] = "Cada hora los {0}",
            [CronPhrase.EveryMonth] = "Cada mes",
            [CronPhrase.AtSystemReboot] = "Al reiniciar el sistema",
            [CronPhrase.AtTime] = "a las {0}",
            [CronPhrase.EveryXMinutes] = "Cada {0} minutos",
            [CronPhrase.EveryXHours] = "Cada {0} horas",
            [CronPhrase.EveryXHoursOn] = "Cada {0} horas los {1}",
            [CronPhrase.EveryMonthOnDay] = "Cada mes el día {0}",
            [CronPhrase.EveryYearOnMonthDay] = "Cada año el día {1} de {0}",
            [CronPhrase.EveryYearOnDates] = "Cada año {0}",
            [CronPhrase.MonthAndDay] = "el día {1} de {0}",
            [CronPhrase.EveryDayInMonth] = "Cada día en {0}",
            [CronPhrase.EveryXMonths] = "Cada {0} meses",
            [CronPhrase.OnDayAndWeek] = "El {0} y los {1}",
            [CronPhrase.EveryDayOfWeek] = "Cada {0}",
            [CronPhrase.EveryDayOfWeekRange] = "De {0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "Cada {0} en {1}",
            [CronPhrase.EveryXMonthsOnDay] = "Cada {0} meses el día {1}",
            [CronPhrase.EveryHourFromTo] = "Cada hora de {0} a {1}",
            [CronPhrase.EveryMinuteFromTo] = "Cada minuto de {0} a {1}",
            [CronPhrase.EveryDayAtTimes] = "Cada día a las {0}",
            [CronPhrase.AtTimesOnDays] = "A las {0} los {1}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "A las {0} los días {1} de cada mes",
            [CronPhrase.TimePatternOnDays] = "{0} los {1}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "{0} los días {1} de cada mes",
            [CronPhrase.EveryDayFromDayRange] = "Cada día del {0}",
            [CronPhrase.NthWeekdayOfMonth] = "Cada {0} {1} del mes",
            [CronPhrase.LastDayOfWeekInMonth] = "Último {0} del mes",
            [CronPhrase.LastWeekdayOfMonth] = "Último día laborable del mes",
            [CronPhrase.LastDayOfMonth] = "Último día del mes",
            [CronPhrase.NearestWeekdayToDay] = "Día laborable más cercano al {0} del mes",
            [CronPhrase.InYears] = "en {0}",
            [CronPhrase.EveryXYears] = "cada {0} años",
            [CronPhrase.EveryXYearsStartingIn] = "cada {0} años a partir de {1}",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> FrenchPhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "Chaque jour",
            [CronPhrase.EveryMinute] = "Chaque minute",
            [CronPhrase.EverySecond] = "Chaque seconde",
            [CronPhrase.EveryXSeconds] = "Toutes les {0} secondes",
            [CronPhrase.AtSecondOfEveryMinute] = "À la seconde {0} de chaque minute",
            [CronPhrase.AtSecondsOfEveryMinute] = "Aux secondes {0} de chaque minute",
            [CronPhrase.AtSecond] = "à la seconde {0}",
            [CronPhrase.AtSeconds] = "aux secondes {0}",
            [CronPhrase.EverySecondDuringSchedule] = "{0}, chaque seconde pendant cette minute planifiée",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}, toutes les {1} secondes pendant cette minute planifiée",
            [CronPhrase.EveryHour] = "Chaque heure",
            [CronPhrase.EveryHourOn] = "Chaque heure le {0}",
            [CronPhrase.EveryMonth] = "Chaque mois",
            [CronPhrase.AtSystemReboot] = "Au redémarrage du système",
            [CronPhrase.AtTime] = "à {0}",
            [CronPhrase.EveryXMinutes] = "Toutes les {0} minutes",
            [CronPhrase.EveryXHours] = "Toutes les {0} heures",
            [CronPhrase.EveryXHoursOn] = "Toutes les {0} heures le {1}",
            [CronPhrase.EveryMonthOnDay] = "Chaque mois le {0}",
            [CronPhrase.EveryYearOnMonthDay] = "Chaque année le {1} {0}",
            [CronPhrase.EveryYearOnDates] = "Chaque année {0}",
            [CronPhrase.MonthAndDay] = "le {1} {0}",
            [CronPhrase.EveryDayInMonth] = "Chaque jour en {0}",
            [CronPhrase.EveryXMonths] = "Tous les {0} mois",
            [CronPhrase.OnDayAndWeek] = "Le {0} et le {1}",
            [CronPhrase.EveryDayOfWeek] = "Chaque {0}",
            [CronPhrase.EveryDayOfWeekRange] = "Du {0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "Chaque {0} en {1}",
            [CronPhrase.EveryXMonthsOnDay] = "Tous les {0} mois le {1}",
            [CronPhrase.EveryHourFromTo] = "Chaque heure de {0} à {1}",
            [CronPhrase.EveryMinuteFromTo] = "Chaque minute de {0} à {1}",
            [CronPhrase.EveryDayAtTimes] = "Chaque jour à {0}",
            [CronPhrase.AtTimesOnDays] = "À {0} les {1}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "À {0} les {1} de chaque mois",
            [CronPhrase.TimePatternOnDays] = "{0} les {1}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "{0} les {1} de chaque mois",
            [CronPhrase.EveryDayFromDayRange] = "Chaque jour du {0}",
            [CronPhrase.NthWeekdayOfMonth] = "Chaque {0} {1} du mois",
            [CronPhrase.LastDayOfWeekInMonth] = "Dernier {0} du mois",
            [CronPhrase.LastWeekdayOfMonth] = "Dernier jour ouvré du mois",
            [CronPhrase.LastDayOfMonth] = "Dernier jour du mois",
            [CronPhrase.NearestWeekdayToDay] = "Jour ouvré le plus proche du {0} du mois",
            [CronPhrase.InYears] = "en {0}",
            [CronPhrase.EveryXYears] = "tous les {0} ans",
            [CronPhrase.EveryXYearsStartingIn] = "tous les {0} ans à partir de {1}",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> GermanPhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "Jeden Tag",
            [CronPhrase.EveryMinute] = "Jede Minute",
            [CronPhrase.EverySecond] = "Jede Sekunde",
            [CronPhrase.EveryXSeconds] = "Alle {0} Sekunden",
            [CronPhrase.AtSecondOfEveryMinute] = "In Sekunde {0} jeder Minute",
            [CronPhrase.AtSecondsOfEveryMinute] = "In den Sekunden {0} jeder Minute",
            [CronPhrase.AtSecond] = "in Sekunde {0}",
            [CronPhrase.AtSeconds] = "in den Sekunden {0}",
            [CronPhrase.EverySecondDuringSchedule] = "{0}, jede Sekunde während dieser geplanten Minute",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}, alle {1} Sekunden während dieser geplanten Minute",
            [CronPhrase.EveryHour] = "Jede Stunde",
            [CronPhrase.EveryHourOn] = "Jede Stunde am {0}",
            [CronPhrase.EveryMonth] = "Jeden Monat",
            [CronPhrase.AtSystemReboot] = "Beim Systemneustart",
            [CronPhrase.AtTime] = "um {0} Uhr",
            [CronPhrase.EveryXMinutes] = "Alle {0} Minuten",
            [CronPhrase.EveryXHours] = "Alle {0} Stunden",
            [CronPhrase.EveryXHoursOn] = "Alle {0} Stunden am {1}",
            [CronPhrase.EveryMonthOnDay] = "Jeden Monat am {0}",
            [CronPhrase.EveryYearOnMonthDay] = "Jedes Jahr am {1} im {0}",
            [CronPhrase.EveryYearOnDates] = "Jedes Jahr {0}",
            [CronPhrase.MonthAndDay] = "am {1} im {0}",
            [CronPhrase.EveryDayInMonth] = "Jeden Tag im {0}",
            [CronPhrase.EveryXMonths] = "Alle {0} Monate",
            [CronPhrase.OnDayAndWeek] = "Am {0} und am {1}",
            [CronPhrase.EveryDayOfWeek] = "Jeden {0}",
            [CronPhrase.EveryDayOfWeekRange] = "Von {0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "Jeden {0} im {1}",
            [CronPhrase.EveryXMonthsOnDay] = "Alle {0} Monate am {1}",
            [CronPhrase.EveryHourFromTo] = "Jede Stunde von {0} bis {1}",
            [CronPhrase.EveryMinuteFromTo] = "Jede Minute von {0} bis {1}",
            [CronPhrase.EveryDayAtTimes] = "Jeden Tag um {0} Uhr",
            [CronPhrase.AtTimesOnDays] = "Um {0} Uhr am {1}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "Um {0} Uhr an den Tagen {1} jedes Monats",
            [CronPhrase.TimePatternOnDays] = "{0} am {1}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "{0} an den Tagen {1} jedes Monats",
            [CronPhrase.EveryDayFromDayRange] = "Jeden Tag vom {0}",
            [CronPhrase.NthWeekdayOfMonth] = "Jeden {0} {1} des Monats",
            [CronPhrase.LastDayOfWeekInMonth] = "Letzter {0} des Monats",
            [CronPhrase.LastWeekdayOfMonth] = "Letzter Werktag des Monats",
            [CronPhrase.LastDayOfMonth] = "Letzter Tag des Monats",
            [CronPhrase.NearestWeekdayToDay] = "Nächster Werktag zum {0} des Monats",
            [CronPhrase.InYears] = "in {0}",
            [CronPhrase.EveryXYears] = "alle {0} Jahre",
            [CronPhrase.EveryXYearsStartingIn] = "alle {0} Jahre ab {1}",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> PortuguesePhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "Todos os dias",
            [CronPhrase.EveryMinute] = "A cada minuto",
            [CronPhrase.EverySecond] = "A cada segundo",
            [CronPhrase.EveryXSeconds] = "A cada {0} segundos",
            [CronPhrase.AtSecondOfEveryMinute] = "No segundo {0} de cada minuto",
            [CronPhrase.AtSecondsOfEveryMinute] = "Nos segundos {0} de cada minuto",
            [CronPhrase.AtSecond] = "no segundo {0}",
            [CronPhrase.AtSeconds] = "nos segundos {0}",
            [CronPhrase.EverySecondDuringSchedule] = "{0}, a cada segundo durante esse minuto programado",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}, a cada {1} segundos durante esse minuto programado",
            [CronPhrase.EveryHour] = "A cada hora",
            [CronPhrase.EveryHourOn] = "A cada hora em {0}",
            [CronPhrase.EveryMonth] = "Todo mês",
            [CronPhrase.AtSystemReboot] = "Na reinicialização do sistema",
            [CronPhrase.AtTime] = "às {0}",
            [CronPhrase.EveryXMinutes] = "A cada {0} minutos",
            [CronPhrase.EveryXHours] = "A cada {0} horas",
            [CronPhrase.EveryXHoursOn] = "A cada {0} horas em {1}",
            [CronPhrase.EveryMonthOnDay] = "Todo mês no dia {0}",
            [CronPhrase.EveryYearOnMonthDay] = "Todo ano no dia {1} de {0}",
            [CronPhrase.EveryYearOnDates] = "Todo ano {0}",
            [CronPhrase.MonthAndDay] = "no dia {1} de {0}",
            [CronPhrase.EveryDayInMonth] = "Todos os dias em {0}",
            [CronPhrase.EveryXMonths] = "A cada {0} meses",
            [CronPhrase.OnDayAndWeek] = "No dia {0} e em {1}",
            [CronPhrase.EveryDayOfWeek] = "Em {0}",
            [CronPhrase.EveryDayOfWeekRange] = "De {0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "Em {0} em {1}",
            [CronPhrase.EveryXMonthsOnDay] = "A cada {0} meses no dia {1}",
            [CronPhrase.EveryHourFromTo] = "A cada hora das {0} às {1}",
            [CronPhrase.EveryMinuteFromTo] = "A cada minuto das {0} às {1}",
            [CronPhrase.EveryDayAtTimes] = "Todos os dias às {0}",
            [CronPhrase.AtTimesOnDays] = "Às {0} em {1}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "Às {0} nos dias {1} de cada mês",
            [CronPhrase.TimePatternOnDays] = "{0} em {1}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "{0} nos dias {1} de cada mês",
            [CronPhrase.EveryDayFromDayRange] = "Todos os dias do {0}",
            [CronPhrase.NthWeekdayOfMonth] = "Toda {0} {1} do mês",
            [CronPhrase.LastDayOfWeekInMonth] = "Última {0} do mês",
            [CronPhrase.LastWeekdayOfMonth] = "Último dia útil do mês",
            [CronPhrase.LastDayOfMonth] = "Último dia do mês",
            [CronPhrase.NearestWeekdayToDay] = "Dia útil mais próximo do {0} do mês",
            [CronPhrase.InYears] = "em {0}",
            [CronPhrase.EveryXYears] = "a cada {0} anos",
            [CronPhrase.EveryXYearsStartingIn] = "a cada {0} anos a partir de {1}",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> ItalianPhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "Ogni giorno",
            [CronPhrase.EveryMinute] = "Ogni minuto",
            [CronPhrase.EverySecond] = "Ogni secondo",
            [CronPhrase.EveryXSeconds] = "Ogni {0} secondi",
            [CronPhrase.AtSecondOfEveryMinute] = "Al secondo {0} di ogni minuto",
            [CronPhrase.AtSecondsOfEveryMinute] = "Ai secondi {0} di ogni minuto",
            [CronPhrase.AtSecond] = "al secondo {0}",
            [CronPhrase.AtSeconds] = "ai secondi {0}",
            [CronPhrase.EverySecondDuringSchedule] = "{0}, ogni secondo durante quel minuto programmato",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}, ogni {1} secondi durante quel minuto programmato",
            [CronPhrase.EveryHour] = "Ogni ora",
            [CronPhrase.EveryHourOn] = "Ogni ora di {0}",
            [CronPhrase.EveryMonth] = "Ogni mese",
            [CronPhrase.AtSystemReboot] = "Al riavvio del sistema",
            [CronPhrase.AtTime] = "alle {0}",
            [CronPhrase.EveryXMinutes] = "Ogni {0} minuti",
            [CronPhrase.EveryXHours] = "Ogni {0} ore",
            [CronPhrase.EveryXHoursOn] = "Ogni {0} ore di {1}",
            [CronPhrase.EveryMonthOnDay] = "Ogni mese il giorno {0}",
            [CronPhrase.EveryYearOnMonthDay] = "Ogni anno il giorno {1} di {0}",
            [CronPhrase.EveryYearOnDates] = "Ogni anno {0}",
            [CronPhrase.MonthAndDay] = "il giorno {1} di {0}",
            [CronPhrase.EveryDayInMonth] = "Ogni giorno in {0}",
            [CronPhrase.EveryXMonths] = "Ogni {0} mesi",
            [CronPhrase.OnDayAndWeek] = "Il giorno {0} e di {1}",
            [CronPhrase.EveryDayOfWeek] = "Ogni {0}",
            [CronPhrase.EveryDayOfWeekRange] = "Da {0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "Ogni {0} in {1}",
            [CronPhrase.EveryXMonthsOnDay] = "Ogni {0} mesi il giorno {1}",
            [CronPhrase.EveryHourFromTo] = "Ogni ora dalle {0} alle {1}",
            [CronPhrase.EveryMinuteFromTo] = "Ogni minuto dalle {0} alle {1}",
            [CronPhrase.EveryDayAtTimes] = "Ogni giorno alle {0}",
            [CronPhrase.AtTimesOnDays] = "Alle {0} di {1}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "Alle {0} nei giorni {1} di ogni mese",
            [CronPhrase.TimePatternOnDays] = "{0} di {1}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "{0} nei giorni {1} di ogni mese",
            [CronPhrase.EveryDayFromDayRange] = "Ogni giorno dal {0}",
            [CronPhrase.NthWeekdayOfMonth] = "Ogni {0} {1} del mese",
            [CronPhrase.LastDayOfWeekInMonth] = "Ultimo {0} del mese",
            [CronPhrase.LastWeekdayOfMonth] = "Ultimo giorno feriale del mese",
            [CronPhrase.LastDayOfMonth] = "Ultimo giorno del mese",
            [CronPhrase.NearestWeekdayToDay] = "Giorno feriale più vicino al {0} del mese",
            [CronPhrase.InYears] = "in {0}",
            [CronPhrase.EveryXYears] = "ogni {0} anni",
            [CronPhrase.EveryXYearsStartingIn] = "ogni {0} anni a partire dal {1}",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> DutchPhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "Elke dag",
            [CronPhrase.EveryMinute] = "Elke minuut",
            [CronPhrase.EverySecond] = "Elke seconde",
            [CronPhrase.EveryXSeconds] = "Elke {0} seconden",
            [CronPhrase.AtSecondOfEveryMinute] = "Op seconde {0} van elke minuut",
            [CronPhrase.AtSecondsOfEveryMinute] = "Op seconden {0} van elke minuut",
            [CronPhrase.AtSecond] = "op seconde {0}",
            [CronPhrase.AtSeconds] = "op seconden {0}",
            [CronPhrase.EverySecondDuringSchedule] = "{0}, elke seconde tijdens die geplande minuut",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}, elke {1} seconden tijdens die geplande minuut",
            [CronPhrase.EveryHour] = "Elk uur",
            [CronPhrase.EveryHourOn] = "Elk uur op {0}",
            [CronPhrase.EveryMonth] = "Elke maand",
            [CronPhrase.AtSystemReboot] = "Bij het opnieuw opstarten van het systeem",
            [CronPhrase.AtTime] = "om {0}",
            [CronPhrase.EveryXMinutes] = "Elke {0} minuten",
            [CronPhrase.EveryXHours] = "Elke {0} uur",
            [CronPhrase.EveryXHoursOn] = "Elke {0} uur op {1}",
            [CronPhrase.EveryMonthOnDay] = "Elke maand op de {0}",
            [CronPhrase.EveryYearOnMonthDay] = "Elk jaar op {1} {0}",
            [CronPhrase.EveryYearOnDates] = "Elk jaar {0}",
            [CronPhrase.MonthAndDay] = "op {1} {0}",
            [CronPhrase.EveryDayInMonth] = "Elke dag in {0}",
            [CronPhrase.EveryXMonths] = "Elke {0} maanden",
            [CronPhrase.OnDayAndWeek] = "Op de {0} en op {1}",
            [CronPhrase.EveryDayOfWeek] = "Elke {0}",
            [CronPhrase.EveryDayOfWeekRange] = "Van {0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "Elke {0} in {1}",
            [CronPhrase.EveryXMonthsOnDay] = "Elke {0} maanden op de {1}",
            [CronPhrase.EveryHourFromTo] = "Elk uur van {0} tot {1}",
            [CronPhrase.EveryMinuteFromTo] = "Elke minuut van {0} tot {1}",
            [CronPhrase.EveryDayAtTimes] = "Elke dag om {0}",
            [CronPhrase.AtTimesOnDays] = "Om {0} op {1}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "Om {0} op de {1} van elke maand",
            [CronPhrase.TimePatternOnDays] = "{0} op {1}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "{0} op de {1} van elke maand",
            [CronPhrase.EveryDayFromDayRange] = "Elke dag van de {0}",
            [CronPhrase.NthWeekdayOfMonth] = "Elke {0} {1} van de maand",
            [CronPhrase.LastDayOfWeekInMonth] = "Laatste {0} van de maand",
            [CronPhrase.LastWeekdayOfMonth] = "Laatste werkdag van de maand",
            [CronPhrase.LastDayOfMonth] = "Laatste dag van de maand",
            [CronPhrase.NearestWeekdayToDay] = "Werkdag het dichtst bij de {0} van de maand",
            [CronPhrase.InYears] = "in {0}",
            [CronPhrase.EveryXYears] = "elke {0} jaar",
            [CronPhrase.EveryXYearsStartingIn] = "elke {0} jaar vanaf {1}",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> ChinesePhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "每天",
            [CronPhrase.EveryMinute] = "每分钟",
            [CronPhrase.EverySecond] = "每秒",
            [CronPhrase.EveryXSeconds] = "每 {0} 秒",
            [CronPhrase.AtSecondOfEveryMinute] = "每分钟第 {0} 秒",
            [CronPhrase.AtSecondsOfEveryMinute] = "每分钟第 {0} 秒",
            [CronPhrase.AtSecond] = "第 {0} 秒",
            [CronPhrase.AtSeconds] = "第 {0} 秒",
            [CronPhrase.EverySecondDuringSchedule] = "{0}，在该计划分钟内每秒",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}，在该计划分钟内每 {1} 秒",
            [CronPhrase.EveryHour] = "每小时",
            [CronPhrase.EveryHourOn] = "{0}每小时",
            [CronPhrase.EveryMonth] = "每月",
            [CronPhrase.AtSystemReboot] = "系统重启时",
            [CronPhrase.AtTime] = "{0}",
            [CronPhrase.EveryXMinutes] = "每 {0} 分钟",
            [CronPhrase.EveryXHours] = "每 {0} 小时",
            [CronPhrase.EveryXHoursOn] = "每 {0} 小时（{1}）",
            [CronPhrase.EveryMonthOnDay] = "每月第 {0} 天",
            [CronPhrase.EveryYearOnMonthDay] = "每年{0}第 {1} 天",
            [CronPhrase.EveryYearOnDates] = "每年{0}",
            [CronPhrase.MonthAndDay] = "{0}第 {1} 天",
            [CronPhrase.EveryDayInMonth] = "{0}每天",
            [CronPhrase.EveryXMonths] = "每 {0} 个月",
            [CronPhrase.OnDayAndWeek] = "每月第 {0} 天和{1}",
            [CronPhrase.EveryDayOfWeek] = "每{0}",
            [CronPhrase.EveryDayOfWeekRange] = "每{0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "{1}每{0}",
            [CronPhrase.EveryXMonthsOnDay] = "每 {0} 个月的第 {1} 天",
            [CronPhrase.EveryHourFromTo] = "每小时从{0}到{1}",
            [CronPhrase.EveryMinuteFromTo] = "每分钟从{0}到{1}",
            [CronPhrase.EveryDayAtTimes] = "每天{0}",
            [CronPhrase.AtTimesOnDays] = "{1}{0}",
            [CronPhrase.AtTimesOnDaysOfMonth] = "每月第{1}天的{0}",
            [CronPhrase.TimePatternOnDays] = "{1}{0}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "每月第{1}天{0}",
            [CronPhrase.EveryDayFromDayRange] = "每天从{0}",
            [CronPhrase.NthWeekdayOfMonth] = "每月第{0}个{1}",
            [CronPhrase.LastDayOfWeekInMonth] = "每月最后一个{0}",
            [CronPhrase.LastWeekdayOfMonth] = "每月最后一个工作日",
            [CronPhrase.LastDayOfMonth] = "每月最后一天",
            [CronPhrase.NearestWeekdayToDay] = "每月最接近第{0}天的工作日",
            [CronPhrase.InYears] = "在 {0} 年",
            [CronPhrase.EveryXYears] = "每 {0} 年",
            [CronPhrase.EveryXYearsStartingIn] = "从 {1} 年起每 {0} 年",

        };

    private static readonly IReadOnlyDictionary<CronPhrase, string> JapanesePhrases =
        new Dictionary<CronPhrase, string>
        {
            [CronPhrase.EveryDay] = "毎日",
            [CronPhrase.EveryMinute] = "毎分",
            [CronPhrase.EverySecond] = "毎秒",
            [CronPhrase.EveryXSeconds] = "{0}秒ごと",
            [CronPhrase.AtSecondOfEveryMinute] = "毎分{0}秒",
            [CronPhrase.AtSecondsOfEveryMinute] = "毎分{0}秒",
            [CronPhrase.AtSecond] = "{0}秒に",
            [CronPhrase.AtSeconds] = "{0}秒に",
            [CronPhrase.EverySecondDuringSchedule] = "{0}、その予定された1分間は毎秒",
            [CronPhrase.EveryXSecondsDuringSchedule] = "{0}、その予定された1分間は{1}秒ごと",
            [CronPhrase.EveryHour] = "毎時",
            [CronPhrase.EveryHourOn] = "{0}に毎時",
            [CronPhrase.EveryMonth] = "毎月",
            [CronPhrase.AtSystemReboot] = "システム再起動時",
            [CronPhrase.AtTime] = "{0}に",
            [CronPhrase.EveryXMinutes] = "{0}分ごと",
            [CronPhrase.EveryXHours] = "{0}時間ごと",
            [CronPhrase.EveryXHoursOn] = "{1}に{0}時間ごと",
            [CronPhrase.EveryMonthOnDay] = "毎月{0}日",
            [CronPhrase.EveryYearOnMonthDay] = "毎年{0}{1}日",
            [CronPhrase.EveryYearOnDates] = "毎年{0}",
            [CronPhrase.MonthAndDay] = "{0}{1}日",
            [CronPhrase.EveryDayInMonth] = "{0}は毎日",
            [CronPhrase.EveryXMonths] = "{0}か月ごと",
            [CronPhrase.OnDayAndWeek] = "毎月{0}日と{1}",
            [CronPhrase.EveryDayOfWeek] = "毎週{0}",
            [CronPhrase.EveryDayOfWeekRange] = "毎週{0}",
            [CronPhrase.EveryDayOfWeekInMonth] = "{1}の毎週{0}",
            [CronPhrase.EveryXMonthsOnDay] = "{0}か月ごとの{1}日",
            [CronPhrase.EveryHourFromTo] = "{0}から{1}まで毎時",
            [CronPhrase.EveryMinuteFromTo] = "{0}から{1}まで毎分",
            [CronPhrase.EveryDayAtTimes] = "毎日{0}に",
            [CronPhrase.AtTimesOnDays] = "{1}の{0}に",
            [CronPhrase.AtTimesOnDaysOfMonth] = "毎月{1}日の{0}に",
            [CronPhrase.TimePatternOnDays] = "{1}に{0}",
            [CronPhrase.TimePatternOnDaysOfMonth] = "毎月{1}日に{0}",
            [CronPhrase.EveryDayFromDayRange] = "{0}の間は毎日",
            [CronPhrase.NthWeekdayOfMonth] = "毎月第{0}{1}",
            [CronPhrase.LastDayOfWeekInMonth] = "毎月最後の{0}",
            [CronPhrase.LastWeekdayOfMonth] = "毎月最後の平日",
            [CronPhrase.LastDayOfMonth] = "毎月末日",
            [CronPhrase.NearestWeekdayToDay] = "毎月{0}日に最も近い平日",
            [CronPhrase.InYears] = "{0}年",
            [CronPhrase.EveryXYears] = "{0}年ごと",
            [CronPhrase.EveryXYearsStartingIn] = "{1}年から{0}年ごと",

        };

    private static string BuildHumanReadable(
        string cron,
        CronSettings settings,
        TimeZoneInfo? timeZone,
        ScheduleLocalization localization)
    {
        var trimmedCron = cron.Trim();
        if (trimmedCron.Equals("@reboot", StringComparison.OrdinalIgnoreCase))
            return localization.Phrase(AtSystemReboot);

        if (CronAliases.TryGetValue(trimmedCron, out var expandedCron))
        {
            cron = expandedCron;
        }
        else if (trimmedCron.StartsWith('@'))
        {
            int partCount = trimmedCron.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

            throw new InvalidCronExpressionException(
                cron,
                $"expected 5 parts but got {partCount}",
                new CronValidationError(
                    CronValidationErrorCodes.UnsupportedSyntax,
                    $"unsupported syntax '{trimmedCron}'",
                    "expression",
                    trimmedCron));
        }

        var daysMap = DayNameProvider.ResolveDayMap(settings, localization.Provider);
        var grammar = LocalizationGrammar.ForLanguage(localization.Language, localization.Provider);

        var fields = ParseCronFields(cron);
        string minute = fields.Minute;
        string hour = fields.Hour;
        string dayOfMonth = fields.DayOfMonth;
        string month = NormalizeNamedValues(fields.Month, NamedMonths);
        string dayOfWeek = NormalizeNamedValues(fields.DayOfWeek, NamedWeekdays);

        ValidateFields(cron, minute, hour, dayOfMonth, month, dayOfWeek);

        if (fields.IsQuartz)
        {
            ValidateField(cron, fields.Second!, "second", 0, 59);
            if (fields.Year is not null)
                ValidateField(cron, fields.Year, "year", 1970, 2099);
        }

        string time = FormatTime(
            hour,
            minute,
            fields.Second,
            timeZone,
            settings,
            localization);

        string Complete(string description)
        {
            description = ApplySecondConstraint(
                description,
                fields.Second,
                minute,
                hour,
                dayOfMonth,
                month,
                dayOfWeek,
                time,
                localization,
                grammar);
            return ApplyYearConstraint(description, fields.Year, localization, grammar);
        }

        if (minute == "*" && hour == "*" && dayOfMonth == "*" && month == "*" && dayOfWeek == "*")
            return Complete(localization.Phrase(EveryMinute));

        // --- Quartz special characters: L, W, # ---

        // day-of-week: 2#1 → "Every first Monday of the month"
        // Quartz day-of-week is 1-based (1=Sun…7=Sat); daysMap is 0-based (0=Sun…6=Sat)
        if (dayOfWeek.Contains('#'))
        {
            var (occurrence, dayName) = DescribeNthWeekday(dayOfWeek, daysMap, grammar, localization);
            return Complete($"{localization.Phrase(NthWeekdayOfMonth, occurrence, dayName)} {localization.Phrase(AtTime, time)}");
        }

        // day-of-week: 2L → "Last Monday of the month" (Quartz 1-based, convert to 0-based)
        if (dayOfWeek.EndsWith('L') && dayOfWeek != "L")
        {
            var quartzDay = int.TryParse(dayOfWeek.TrimEnd('L'), out var qd) ? qd : -1;
            var standardDay = (quartzDay - 1).ToString();
            var dayName = GetDayName(standardDay, daysMap, localization);
            return Complete($"{localization.Phrase(LastDayOfWeekInMonth, dayName)} {localization.Phrase(AtTime, time)}");
        }

        // day-of-month: LW → "Last weekday of the month"
        if (dayOfMonth.Equals("LW", StringComparison.OrdinalIgnoreCase))
            return Complete($"{localization.Phrase(LastWeekdayOfMonth)} {localization.Phrase(AtTime, time)}");

        // day-of-month: L → "Last day of the month"
        if (dayOfMonth == "L")
            return Complete($"{localization.Phrase(LastDayOfMonth)} {localization.Phrase(AtTime, time)}");

        // day-of-month: 15W → "Nearest weekday to the 15th"
        if (dayOfMonth.EndsWith('W'))
        {
            var baseDay = grammar.FormatOrdinal(dayOfMonth.TrimEnd('W'));
            return Complete($"{localization.Phrase(NearestWeekdayToDay, baseDay)} {localization.Phrase(AtTime, time)}");
        }

        // --- Range and list patterns ---

        if (TryDescribeTimePattern(
                hour,
                minute,
                timeZone,
                settings,
                localization,
                grammar,
                out var timePattern,
                out var isTimeList))
        {
            if (dayOfWeek != "*" && dayOfWeek != "?")
            {
                var days = JoinDays(dayOfWeek, daysMap, grammar, localization);
                return Complete(isTimeList
                    ? localization.Phrase(AtTimesOnDays, timePattern, days)
                    : localization.Phrase(TimePatternOnDays, timePattern, days));
            }

            if (dayOfMonth != "*")
            {
                var days = DescribeOrdinals(dayOfMonth, grammar);
                return Complete(isTimeList
                    ? localization.Phrase(AtTimesOnDaysOfMonth, timePattern, days)
                    : localization.Phrase(TimePatternOnDaysOfMonth, timePattern, days));
            }

            return Complete(isTimeList ? localization.Phrase(EveryDayAtTimes, timePattern) : timePattern);
        }

        if (dayOfMonth.Contains('-') && (dayOfWeek == "*" || dayOfWeek == "?"))
        {
            var dayRange = DescribeOrdinals(dayOfMonth, grammar);
            return Complete($"{localization.Phrase(EveryDayFromDayRange, dayRange)} {localization.Phrase(AtTime, time)}");
        }

        if (minute.StartsWith("*/") && hour == "*")
        {
            var interval = minute.Replace("*/", "");
            return Complete(interval == "1" ? localization.Phrase(EveryMinute) : localization.Phrase(EveryXMinutes, interval));
        }

        if ((hour == "*" || hour.StartsWith("*/")) && minute == "0")
        {
            var interval = hour == "*" ? "1" : hour.Replace("*/", "");
            var hasDayConstraint = dayOfWeek != "*" && !IsAllDays(dayOfWeek);
            if (interval == "1")
            {
                return Complete(hasDayConstraint
                    ? localization.Phrase(EveryHourOn, JoinDays(dayOfWeek, daysMap, grammar, localization))
                    : localization.Phrase(EveryHour));
            }

            return Complete(hasDayConstraint
                ? localization.Phrase(EveryXHoursOn, interval, JoinDays(dayOfWeek, daysMap, grammar, localization))
                : localization.Phrase(EveryXHours, interval));
        }

        if ((dayOfWeek == "*" || dayOfWeek == "?") && dayOfMonth == "*")
        {
            if (month.StartsWith("*/"))
            {
                var interval = month.Replace("*/", "");
                var monthPhrase = interval == "1"
                    ? localization.Phrase(EveryMonth)
                    : localization.Phrase(EveryXMonths, interval);
                return Complete($"{monthPhrase} {localization.Phrase(AtTime, time)}");
            }

            if (TryGetMonthName(month, localization, out var monthName))
                return Complete($"{localization.Phrase(EveryDayInMonth, monthName)} {localization.Phrase(AtTime, time)}");

            if (TryDescribeMonths(month, localization, grammar, out var months))
                return Complete($"{localization.Phrase(EveryDayInMonth, months)} {localization.Phrase(AtTime, time)}");

            return Complete(localization.Phrase(EveryDay) + " " + localization.Phrase(AtTime, time));
        }

        if (dayOfWeek != "*" && dayOfMonth == "*")
        {
            if (TryGetMonthName(month, localization, out var monthName))
                return Complete($"{localization.Phrase(EveryDayOfWeekInMonth, JoinDays(dayOfWeek, daysMap, grammar, localization), monthName)} {localization.Phrase(AtTime, time)}");

            if (TryDescribeMonths(month, localization, grammar, out var months))
                return Complete($"{localization.Phrase(EveryDayOfWeekInMonth, JoinDays(dayOfWeek, daysMap, grammar, localization), months)} {localization.Phrase(AtTime, time)}");

            var dayPhrase = localization.Phrase(
                dayOfWeek.Contains('-') && !dayOfWeek.Contains(',')
                    ? EveryDayOfWeekRange
                    : EveryDayOfWeek,
                JoinDays(dayOfWeek, daysMap, grammar, localization));
            return Complete($"{dayPhrase} {localization.Phrase(AtTime, time)}");
        }

        if (dayOfMonth != "*" && (dayOfWeek == "*" || dayOfWeek == "?"))
        {
            var ordinal = DescribeOrdinals(dayOfMonth, grammar);

            if (month.StartsWith("*/"))
            {
                var interval = month.Replace("*/", "");
                var monthPhrase = interval == "1"
                    ? localization.Phrase(EveryMonthOnDay, ordinal)
                    : localization.Phrase(EveryXMonthsOnDay, interval, ordinal);
                return Complete($"{monthPhrase} {localization.Phrase(AtTime, time)}");
            }

            if (TryGetMonthName(month, localization, out var monthName))
                return Complete($"{localization.Phrase(EveryYearOnMonthDay, monthName, ordinal)} {localization.Phrase(AtTime, time)}");

            if (TryDescribeMonthParts(month, localization, grammar, out var monthParts))
            {
                var dates = monthParts
                    .Select(value => localization.Phrase(MonthAndDay, value, ordinal))
                    .ToList();
                return Complete($"{localization.Phrase(EveryYearOnDates, grammar.Join(dates))} {localization.Phrase(AtTime, time)}");
            }

            return Complete($"{localization.Phrase(EveryMonthOnDay, ordinal)} {localization.Phrase(AtTime, time)}");
        }

        if (dayOfMonth != "*" && dayOfWeek != "*")
            return Complete(
                localization.Phrase(OnDayAndWeek, DescribeOrdinals(dayOfMonth, grammar), JoinDays(dayOfWeek, daysMap, grammar, localization))
                + " " + localization.Phrase(AtTime, time));

        return Complete(cron);
    }

    // "2#1" → "Every first Monday of the month"  (Quartz day 2 = Mon in 1-based, so subtract 1)
    // "6#3" → "Every third Friday of the month"
    private static (string Occurrence, string DayName) DescribeNthWeekday(
        string dayOfWeek,
        IReadOnlyDictionary<string, string> daysMap,
        LocalizationGrammar grammar,
        ScheduleLocalization localization)
    {
        var hashParts = dayOfWeek.Split('#');
        // Quartz uses 1-based day-of-week; daysMap is 0-based
        var standardDay = int.TryParse(hashParts[0], out var qd) ? (qd - 1).ToString() : hashParts[0];
        var dayName = GetDayName(standardDay, daysMap, localization);
        return (grammar.FormatOccurrence(hashParts[1]), dayName);
    }

    private static ParsedCronFields ParseCronFields(string cron)
    {
        string[] parts = cron.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 5)
        {
            return new ParsedCronFields(
                null,
                parts[0],
                parts[1],
                parts[2],
                parts[3],
                parts[4],
                null);
        }

        if (parts.Length is 6 or 7)
        {
            return new ParsedCronFields(
                parts[0],
                parts[1],
                parts[2],
                parts[3] == "?" ? "*" : parts[3],
                parts[4],
                parts[5] == "?" ? "*" : parts[5],
                parts.Length == 7 ? parts[6] : null);
        }

        throw new InvalidCronExpressionException(
            cron,
            new CronValidationError(
                CronValidationErrorCodes.InvalidPartCount,
                $"expected 5 parts but got {parts.Length}",
                "expression",
                cron));
    }

    private static string ApplySecondConstraint(
        string description,
        string? second,
        string minute,
        string hour,
        string dayOfMonth,
        string month,
        string dayOfWeek,
        string formattedTime,
        ScheduleLocalization localization,
        LocalizationGrammar grammar)
    {
        if (second is null)
            return description;

        bool everyMinute = minute == "*" && hour == "*" && dayOfMonth == "*" &&
                           month == "*" && dayOfWeek == "*";

        if (second == "*")
        {
            return everyMinute
                ? localization.Phrase(EverySecond)
                : localization.Phrase(EverySecondDuringSchedule, description);
        }

        var stepParts = second.Split('/');
        if (stepParts.Length == 2)
        {
            var interval = stepParts[1];
            if (everyMinute)
                return interval == "1" ? localization.Phrase(EverySecond) : localization.Phrase(EveryXSeconds, interval);

            return interval == "1"
                ? localization.Phrase(EverySecondDuringSchedule, description)
                : localization.Phrase(EveryXSecondsDuringSchedule, description, interval);
        }

        if (int.TryParse(second, out var fixedSecond))
        {
            if (fixedSecond == 0)
                return description;

            return everyMinute
                ? localization.Phrase(AtSecondOfEveryMinute, fixedSecond)
                : description.Contains(formattedTime, StringComparison.Ordinal)
                    ? description
                    : $"{description} {localization.Phrase(AtSecond, fixedSecond)}";
        }

        var values = DescribeNumericValues(second, SecondValue, grammar, localization);
        return everyMinute
            ? localization.Phrase(AtSecondsOfEveryMinute, values)
            : $"{description} {localization.Phrase(AtSeconds, values)}";
    }

    private static string ApplyYearConstraint(
        string description,
        string? year,
        ScheduleLocalization localization,
        LocalizationGrammar grammar)
    {
        if (year is null or "*")
            return description;

        var stepParts = year.Split('/');
        var constraint = stepParts.Length == 2
            ? stepParts[0] == "*"
                ? localization.Phrase(EveryXYears, stepParts[1])
                : localization.Phrase(EveryXYearsStartingIn, stepParts[1], stepParts[0])
            : localization.Phrase(InYears, DescribeNumericValues(year, YearValue, grammar, localization));
        return localization.Phrase(ScheduleWithYearConstraint, description, constraint);
    }

    private static string DescribeNumericValues(
        string expression,
        CronPhrase valuePhrase,
        LocalizationGrammar grammar,
        ScheduleLocalization localization)
    {
        var descriptions = expression
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part =>
            {
                var range = part.Split('-', StringSplitOptions.TrimEntries);
                return range.Length == 2
                    ? grammar.FormatRange(
                        localization.Phrase(valuePhrase, range[0]),
                        localization.Phrase(valuePhrase, range[1]))
                    : localization.Phrase(valuePhrase, part);
            })
            .ToList();

        return grammar.Join(descriptions);
    }

    private static TimeZoneInfo? ResolveTimeZone(string? timeZoneId)
    {
        return string.IsNullOrWhiteSpace(timeZoneId)
            ? null
            : TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
    }

    private static void ValidateFields(
        string cron,
        string minute,
        string hour,
        string dayOfMonth,
        string month,
        string dayOfWeek)
    {
        ValidateField(cron, minute, "minute", 0, 59);
        ValidateField(cron, hour, "hour", 0, 23);
        ValidateDayOfMonth(cron, dayOfMonth);
        ValidateField(cron, month, "month", 1, 12);
        ValidateDayOfWeek(cron, dayOfWeek);
    }

    private static void ValidateDayOfMonth(string cron, string expression)
    {
        if (expression is "L" or "LW" or "?")
            return;

        if (expression.EndsWith('W') &&
            int.TryParse(expression[..^1], out var nearestWeekday) &&
            nearestWeekday is >= 1 and <= 31)
        {
            return;
        }

        ValidateField(cron, expression, "day-of-month", 1, 31, allowQuestionMark: true);
    }

    private static void ValidateDayOfWeek(string cron, string expression)
    {
        if (expression == "?")
            return;

        if (expression.Contains('#'))
        {
            var parts = expression.Split('#');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out var day) && day is >= 1 and <= 7 &&
                int.TryParse(parts[1], out var occurrence) && occurrence is >= 1 and <= 5)
            {
                return;
            }

            ThrowInvalidField(cron, "day-of-week", expression);
        }

        if (expression.EndsWith('L') &&
            int.TryParse(expression[..^1], out var lastDay) &&
            lastDay is >= 1 and <= 7)
        {
            return;
        }

        ValidateField(cron, expression, "day-of-week", 0, 7, allowQuestionMark: true);
    }

    private static void ValidateField(
        string cron,
        string expression,
        string fieldName,
        int minimum,
        int maximum,
        bool allowQuestionMark = false)
    {
        foreach (var item in expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (item == "*" || allowQuestionMark && item == "?")
                continue;

            var stepParts = item.Split('/');
            if (stepParts.Length > 2 ||
                stepParts.Length == 2 &&
                (!int.TryParse(stepParts[1], out var step) || step < 1 || step > maximum - minimum + 1))
            {
                ThrowInvalidField(cron, fieldName, expression);
            }

            var valueExpression = stepParts[0];
            if (valueExpression == "*")
                continue;

            var rangeParts = valueExpression.Split('-');
            if (rangeParts.Length == 1 && IsInRange(rangeParts[0], minimum, maximum))
                continue;

            if (rangeParts.Length == 2)
            {
                if (IsInRange(rangeParts[0], minimum, maximum, out var start) &&
                    IsInRange(rangeParts[1], minimum, maximum, out var end) &&
                    start <= end)
                {
                    continue;
                }

                ThrowInvalidRange(cron, fieldName, expression);
            }

            ThrowInvalidField(cron, fieldName, expression);
        }

        if (string.IsNullOrWhiteSpace(expression))
            ThrowInvalidField(cron, fieldName, expression);
    }

    private static bool IsInRange(string value, int minimum, int maximum) =>
        IsInRange(value, minimum, maximum, out _);

    private static bool IsInRange(string value, int minimum, int maximum, out int parsed) =>
        int.TryParse(value, out parsed) && parsed >= minimum && parsed <= maximum;

    private static void ThrowInvalidField(string cron, string fieldName, string value) =>
        throw new InvalidCronExpressionException(
            cron,
            new CronValidationError(
                CronValidationErrorCodes.InvalidFieldValue,
                $"invalid {fieldName} value '{value}'",
                fieldName,
                value));

    private static void ThrowInvalidRange(string cron, string fieldName, string value) =>
        throw new InvalidCronExpressionException(
            cron,
            $"invalid {fieldName} value '{value}'",
            new CronValidationError(
                CronValidationErrorCodes.InvalidRange,
                $"invalid {fieldName} range '{value}'",
                fieldName,
                value));

    private static string FormatTime(
        string hour,
        string minute,
        string? second,
        TimeZoneInfo? timeZone,
        CronSettings settings,
        ScheduleLocalization localization)
    {
        int h = int.TryParse(hour.Replace("*/", "0"), out var hParsed) ? hParsed : 0;
        int m = int.TryParse(minute.Replace("*/", "0"), out var mParsed) ? mParsed : 0;
        int s = int.TryParse(second, out var sParsed) ? sParsed : 0;

        return FormatTime(h, m, s, s != 0, timeZone, settings, localization);
    }

    private static string FormatTime(
        int hour,
        int minute,
        TimeZoneInfo? timeZone,
        CronSettings settings,
        ScheduleLocalization localization)
    {
        return FormatTime(hour, minute, 0, false, timeZone, settings, localization);
    }

    private static string FormatTime(
        int hour,
        int minute,
        int second,
        bool ensureSeconds,
        TimeZoneInfo? timeZone,
        CronSettings settings,
        ScheduleLocalization localization)
    {
        DateTime utcTime = new DateTime(2000, 1, 1, hour, minute, second, DateTimeKind.Utc);

        DateTime localTime = timeZone != null
            ? TimeZoneInfo.ConvertTimeFromUtc(utcTime, timeZone)
            : utcTime;

        string? providerFormat = settings.HasTimeFormatOverride ? null : localization.Provider?.DefaultTimeFormat;
        string format = settings.HasTimeFormatOverride
            ? settings.TimeFormat
            : providerFormat ?? localization.DefaultTimeFormat;

        if (ensureSeconds && !Regex.IsMatch(format, @"(?<!\\)s"))
        {
            var minuteMatches = Regex.Matches(format, @"(?<!\\)m{1,2}");
            format = minuteMatches.Count > 0
                ? format.Insert(minuteMatches[^1].Index + minuteMatches[^1].Length, ":ss")
                : $"{format}:ss";
        }

        try
        {
            var formatProvider = localization.Language == "ko"
                ? (IFormatProvider)KoreanLocalizationProvider.ClockFormat
                : System.Globalization.CultureInfo.InvariantCulture;
            return localTime.ToString(format, formatProvider);
        }
        catch (FormatException ex) when (providerFormat is not null)
        {
            throw new ArgumentException(
                "The localization provider's default time format is invalid.",
                nameof(CronSettings.LocalizationProvider),
                ex);
        }
    }

    private static string DescribeOrdinals(string expression, LocalizationGrammar grammar)
    {
        var descriptions = expression
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part =>
            {
                var bounds = part.Split('-', StringSplitOptions.TrimEntries);
                return bounds.Length == 2
                    ? grammar.FormatOrdinalRange(bounds[0], bounds[1])
                    : grammar.FormatOrdinal(part);
            })
            .ToList();

        return grammar.Join(descriptions);
    }

    private static string NormalizeNamedValues(
        string expression,
        IReadOnlyDictionary<string, string> names)
    {
        return NamedValuePattern.Replace(
            expression,
            match => names.TryGetValue(match.Value, out var value) ? value : match.Value);
    }

    private static bool TryDescribeMonths(
        string expression,
        ScheduleLocalization localization,
        LocalizationGrammar grammar,
        out string description)
    {
        description = string.Empty;
        if (!TryDescribeMonthParts(expression, localization, grammar, out var parts))
            return false;

        description = grammar.Join(parts);
        return true;
    }

    private static bool TryDescribeMonthParts(
        string expression,
        ScheduleLocalization localization,
        LocalizationGrammar grammar,
        out List<string> descriptions)
    {
        descriptions = [];

        foreach (var part in expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var range = part.Split('-', StringSplitOptions.TrimEntries);
            if (range.Length == 1 && TryGetMonthName(range[0], localization, out var monthName))
            {
                descriptions.Add(monthName);
                continue;
            }

            if (range.Length == 2 &&
                TryGetMonthName(range[0], localization, out var startMonth) &&
                TryGetMonthName(range[1], localization, out var endMonth))
            {
                descriptions.Add(grammar.FormatRange(startMonth, endMonth));
                continue;
            }

            descriptions = [];
            return false;
        }

        return descriptions.Count > 0;
    }

    private static bool TryGetMonthName(string month, ScheduleLocalization localization, out string monthName)
    {
        monthName = string.Empty;

        if (!int.TryParse(month, out var monthNumber) || monthNumber is < 1 or > 12)
            return false;

        if (localization.Provider?.GetMonthName(monthNumber) is { } customName)
        {
            monthName = customName;
            return true;
        }

        var names = localization.Language switch
        {
            "es" => new string[]
            {
                "enero", "febrero", "marzo", "abril", "mayo", "junio",
                "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
            },
            "fr" => new string[]
            {
                "janvier", "février", "mars", "avril", "mai", "juin",
                "juillet", "août", "septembre", "octobre", "novembre", "décembre"
            },
            "de" => new string[]
            {
                "Januar", "Februar", "März", "April", "Mai", "Juni",
                "Juli", "August", "September", "Oktober", "November", "Dezember"
            },
            "pt" => new string[]
            {
                "janeiro", "fevereiro", "março", "abril", "maio", "junho",
                "julho", "agosto", "setembro", "outubro", "novembro", "dezembro"
            },
            "it" => new string[]
            {
                "gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno",
                "luglio", "agosto", "settembre", "ottobre", "novembre", "dicembre"
            },
            "nl" => new string[]
            {
                "januari", "februari", "maart", "april", "mei", "juni",
                "juli", "augustus", "september", "oktober", "november", "december"
            },
            "zh" => new string[]
            {
                "一月", "二月", "三月", "四月", "五月", "六月",
                "七月", "八月", "九月", "十月", "十一月", "十二月"
            },
            "ja" => new string[]
            {
                "1月", "2月", "3月", "4月", "5月", "6月",
                "7月", "8月", "9月", "10月", "11月", "12月"
            },
            _ => new string[]
            {
                "January", "February", "March", "April", "May", "June",
                "July", "August", "September", "October", "November", "December"
            }
        };

        monthName = names[monthNumber - 1];
        return true;
    }

    private static bool TryDescribeTimePattern(
        string hour,
        string minute,
        TimeZoneInfo? timeZone,
        CronSettings settings,
        ScheduleLocalization localization,
        LocalizationGrammar grammar,
        out string description,
        out bool isTimeList)
    {
        description = string.Empty;
        isTimeList = false;

        if (hour.Contains('-') && int.TryParse(minute, out var fixedMinute))
        {
            var bounds = hour.Split('-', StringSplitOptions.TrimEntries);
            if (bounds.Length == 2 &&
                int.TryParse(bounds[0], out var startHour) &&
                int.TryParse(bounds[1], out var endHour))
            {
                description = localization.Phrase(
                    EveryHourFromTo,
                    FormatTime(startHour, fixedMinute, timeZone, settings, localization),
                    FormatTime(endHour, fixedMinute, timeZone, settings, localization));
                return true;
            }
        }

        if (minute.Contains('-') && int.TryParse(hour, out var fixedHour))
        {
            var bounds = minute.Split('-', StringSplitOptions.TrimEntries);
            if (bounds.Length == 2 &&
                int.TryParse(bounds[0], out var startMinute) &&
                int.TryParse(bounds[1], out var endMinute))
            {
                description = localization.Phrase(
                    EveryMinuteFromTo,
                    FormatTime(fixedHour, startMinute, timeZone, settings, localization),
                    FormatTime(fixedHour, endMinute, timeZone, settings, localization));
                return true;
            }
        }

        if ((hour.Contains(',') || minute.Contains(',')) &&
            TryExpandValues(hour, out var hours) &&
            TryExpandValues(minute, out var minutes))
        {
            var times = (
                from parsedHour in hours
                from parsedMinute in minutes
                select FormatTime(parsedHour, parsedMinute, timeZone, settings, localization))
                .ToList();

            description = grammar.Join(times);
            isTimeList = true;
            return true;
        }

        return false;
    }

    private static bool TryExpandValues(string expression, out List<int> values)
    {
        values = [];

        foreach (var part in expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bounds = part.Split('-', StringSplitOptions.TrimEntries);
            if (bounds.Length == 1 && int.TryParse(bounds[0], out var value))
            {
                values.Add(value);
                continue;
            }

            if (bounds.Length == 2 &&
                int.TryParse(bounds[0], out var start) &&
                int.TryParse(bounds[1], out var end) &&
                start <= end)
            {
                values.AddRange(Enumerable.Range(start, end - start + 1));
                continue;
            }

            values = [];
            return false;
        }

        return values.Count > 0;
    }

    private static bool IsAllDays(string dayOfWeek)
    {
        HashSet<string> all = new() { "0", "1", "2", "3", "4", "5", "6" };
        HashSet<string> input = ExpandDayValues(dayOfWeek)
            .Select(day => day == "7" ? "0" : day)
            .ToHashSet();
        return input.SetEquals(all);
    }

    private static string JoinDays(
        string dayOfWeek,
        IReadOnlyDictionary<string, string> daysMap,
        LocalizationGrammar grammar,
        ScheduleLocalization localization)
    {
        var days = dayOfWeek
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(part => DescribeDayPart(part, daysMap, grammar, localization))
            .Distinct()
            .ToList();

        return days.Count == 0 ? localization.Phrase(Days) : grammar.Join(days);
    }

    private static string DescribeDayPart(
        string part,
        IReadOnlyDictionary<string, string> daysMap,
        LocalizationGrammar grammar,
        ScheduleLocalization localization)
    {
        var bounds = part.Split('-', StringSplitOptions.TrimEntries);
        if (bounds.Length == 2)
        {
            return grammar.FormatRange(
                GetDayName(bounds[0], daysMap, localization),
                GetDayName(bounds[1], daysMap, localization));
        }

        return GetDayName(part, daysMap, localization);
    }

    private static string GetDayName(
        string day, IReadOnlyDictionary<string, string> daysMap, ScheduleLocalization localization) =>
        daysMap.TryGetValue(day, out var name) ? name : localization.Phrase(DayFieldValue, day);

    private static IEnumerable<string> ExpandDayValues(string expression)
    {
        foreach (var part in expression.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bounds = part.Split('-', StringSplitOptions.TrimEntries);
            if (bounds.Length == 2 &&
                int.TryParse(bounds[0], out var start) &&
                int.TryParse(bounds[1], out var end) &&
                start <= end)
            {
                foreach (var day in Enumerable.Range(start, end - start + 1))
                    yield return day.ToString();
            }
            else
            {
                yield return part;
            }
        }
    }

}
