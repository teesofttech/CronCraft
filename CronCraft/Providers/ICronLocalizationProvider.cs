namespace CronCraft.Providers;

/// <summary>Supplies localized schedule descriptions for one language code.</summary>
/// <remarks>
/// Return <see langword="null"/> for optional translations to use the matching built-in
/// language, or English when the language is not built in. Instances can be reused
/// across concurrent conversions, so implementations should be thread-safe.
/// </remarks>
public interface ICronLocalizationProvider
{
    /// <summary>The language code this provider handles, compared case-insensitively.</summary>
    string Language { get; }

    /// <summary>A .NET time format used unless the caller specifies a time format.</summary>
    string? DefaultTimeFormat => null;

    /// <summary>Returns a composite format template for the requested phrase.</summary>
    /// <param name="phrase">The phrase identifier.</param>
    /// <param name="arguments">
    /// The positional arguments that will be substituted into the template. Providers can use
    /// their values to select a plural form. See <see cref="CronPhrase"/> for the argument order.
    /// </param>
    /// <returns>The localized template, or <see langword="null"/> to use the built-in template.</returns>
    string? GetPhrase(CronPhrase phrase, IReadOnlyList<object> arguments) => null;

    /// <summary>Returns a localized day name in the requested format.</summary>
    /// <param name="day">The day of the week.</param>
    /// <param name="format">The requested display format.</param>
    /// <returns>The localized name, or <see langword="null"/> to use the built-in name.</returns>
    string? GetDayName(DayOfWeek day, CronDayNameFormat format) => null;

    /// <summary>Returns the localized name of a month.</summary>
    /// <param name="month">The month number, from 1 for January to 12 for December.</param>
    /// <returns>The localized name, or <see langword="null"/> to use the built-in name.</returns>
    string? GetMonthName(int month) => null;

    /// <summary>Formats a day-of-month ordinal.</summary>
    /// <param name="number">The day of the month.</param>
    /// <returns>The localized ordinal, or <see langword="null"/> to use the built-in ordinal.</returns>
    string? FormatOrdinal(int number) => null;

    /// <summary>Formats an occurrence such as the second Monday of a month.</summary>
    /// <param name="number">The occurrence, from 1 to 5.</param>
    /// <returns>The localized occurrence, or <see langword="null"/> to use the built-in occurrence.</returns>
    string? FormatOccurrence(int number) => null;

    /// <summary>Joins two or more already localized values.</summary>
    /// <param name="values">The values in display order.</param>
    /// <returns>The localized list, or <see langword="null"/> to use built-in list grammar.</returns>
    string? FormatList(IReadOnlyList<string> values) => null;

    /// <summary>Formats a range of already localized values.</summary>
    /// <param name="start">The first value.</param>
    /// <param name="end">The last value.</param>
    /// <returns>The localized range, or <see langword="null"/> to use built-in range grammar.</returns>
    string? FormatRange(string start, string end) => null;

    /// <summary>Formats a range of already localized day-of-month ordinals.</summary>
    /// <param name="start">The first ordinal.</param>
    /// <param name="end">The last ordinal.</param>
    /// <returns>The localized range. The default tries <see cref="FormatRange"/>.</returns>
    string? FormatOrdinalRange(string start, string end) => FormatRange(start, end);
}
