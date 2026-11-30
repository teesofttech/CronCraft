using CronCraft.Providers;

namespace CronCraft.Models
{
    /// <summary>
    /// Configuration options for CronCraft expression parsing and formatting.
    /// </summary>
    public class CronSettings
    {
        private string? _timeFormat;

        /// <summary>
        /// Language used for output formatting.
        /// Built-in values: "en", "es", "fr", "de", "pt", "it", "nl", "zh", "ja", "ko", "tr", and "ar".
        /// Additional language codes can be supplied by a <see cref="LocalizationProvider"/>.
        /// Default is "en".
        /// </summary>
        /// <remarks>Use <c>hi</c> for built-in Hindi output.</remarks>
        public string Language { get; set; } = "en";

        /// <summary>
        /// Optional provider for <see cref="Language"/>. A matching explicit provider takes precedence
        /// over dependency injection registrations.
        /// </summary>
        public ICronLocalizationProvider? LocalizationProvider { get; set; }

        internal ICronLocalizationProvider? GetMatchingLocalizationProvider()
        {
            var provider = LocalizationProvider;
            return provider is not null && string.Equals(Language, provider.Language, StringComparison.OrdinalIgnoreCase)
                ? provider
                : null;
        }

        /// <summary>
        /// Format used for day names in output.
        /// Allowed values: "full", "short", "single", "custom".
        /// Default is "short".
        /// </summary>
        public string DayNameFormat { get; set; } = "short";

        /// <summary>
        /// Optional timezone identifier (IANA or Windows).
        /// If null, UTC is used.
        /// Example: "W. Europe Standard Time".
        /// </summary>
        public string? TimeZone { get; set; }

        /// <summary>
        /// .NET time format string used for rendered times.
        /// Default is "hh:mm tt" for backwards-compatible 12-hour output.
        /// Examples: "hh:mm tt" for 12-hour time, "HH:mm" for 24-hour time.
        /// </summary>
        public string TimeFormat
        {
            get => _timeFormat ?? "hh:mm tt";
            set => _timeFormat = string.IsNullOrWhiteSpace(value) ? null : value;
        }

        internal bool HasTimeFormatOverride => !string.IsNullOrWhiteSpace(_timeFormat);

        /// <summary>
        /// Custom mapping for day names when DayNameFormat is "custom".
        /// </summary>
        public Dictionary<string, string>? CustomDayMappings { get; set; }
    }
}
