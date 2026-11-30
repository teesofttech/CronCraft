using CronCraft.Models;

namespace CronCraft.Providers;

internal static class BuiltInLocalization
{
    internal static IFormatProvider GetClockFormat(string language) => language switch
    {
        "ar" => ArabicLocalizationProvider.ClockFormat,
        "ko" => KoreanLocalizationProvider.ClockFormat,
        "tr" => TurkishLocalizationProvider.ClockFormat,
        "hi" => HindiLocalizationProvider.ClockFormat,
        "ru" => RussianLocalizationProvider.ClockFormat,
        "pl" => PolishLocalizationProvider.ClockFormat,
        _ => System.Globalization.CultureInfo.InvariantCulture
    };

    internal static ICronLocalizationProvider? Resolve(CronSettings settings)
    {
        var custom = settings.GetMatchingLocalizationProvider();
        ICronLocalizationProvider? builtIn = settings.Language?.ToLowerInvariant() switch
        {
            "ar" => ArabicLocalizationProvider.Instance,
            "ko" => KoreanLocalizationProvider.Instance,
            "tr" => TurkishLocalizationProvider.Instance,
            "hi" => HindiLocalizationProvider.Instance,
            "ru" => RussianLocalizationProvider.Instance,
            "pl" => PolishLocalizationProvider.Instance,
            _ => null
        };
        return (custom, builtIn) switch
        {
            (null, _) => builtIn,
            (_, null) => custom,
            _ => new Overlay(custom, builtIn)
        };
    }

    private sealed class Overlay(ICronLocalizationProvider primary, ICronLocalizationProvider fallback)
        : ICronLocalizationProvider
    {
        public string Language => primary.Language;
        public string? DefaultTimeFormat => primary.DefaultTimeFormat ?? fallback.DefaultTimeFormat;

        public string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) =>
            primary.GetPhrase(phrase, arguments) ?? fallback.GetPhrase(phrase, arguments);

        public string? GetDayName(DayOfWeek day, CronDayNameFormat format) =>
            primary.GetDayName(day, format) ?? fallback.GetDayName(day, format);

        public string? GetMonthName(int month) => primary.GetMonthName(month) ?? fallback.GetMonthName(month);
        public string? FormatOrdinal(int number) => primary.FormatOrdinal(number) ?? fallback.FormatOrdinal(number);
        public string? FormatOccurrence(int number) => primary.FormatOccurrence(number) ?? fallback.FormatOccurrence(number);
        public string? FormatList(IReadOnlyList<string> values) => primary.FormatList(values) ?? fallback.FormatList(values);

        public string? FormatRange(string start, string end) =>
            primary.FormatRange(start, end) ?? fallback.FormatRange(start, end);

        public string? FormatOrdinalRange(string start, string end) =>
            primary.FormatOrdinalRange(start, end) ?? fallback.FormatOrdinalRange(start, end);
    }
}
