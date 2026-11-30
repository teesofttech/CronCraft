using System.Globalization;
using System.Text.Json;
using CronCraft.Exceptions;
using CronCraft.Extensions;
using CronCraft.Models;

namespace CronCraft.Tool;

internal static class CronCommand
{
    private const int DefaultOccurrenceCount = 5;
    private const int MaxOccurrenceCount = 100;
    private const string OccurrenceFormat = "yyyy-MM-dd'T'HH:mm:sszzz";

    private static readonly string[] ReferenceTimeFormats =
    [
        "yyyy-MM-dd'T'HH:mmzzz",
        OccurrenceFormat,
        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"
    ];

    private const string Help = """
        Usage:
          croncraft explain "<expression>" [--language <code>] [--day-format <full|short|single>]
                            [--timezone <id>] [--time-format <format>] [--json]
          croncraft validate "<expression>" [--json]
          croncraft next "<expression>" [--timezone <id>] [--from <timestamp>] [--count <n>] [--json]

        Examples:
          croncraft explain "0 9 * * MON-FRI" --language fr --day-format full
          croncraft explain "0 4 * * *" --timezone Europe/London --time-format HH:mm
          croncraft validate "*/15 * * * *" --json
          croncraft next "30 2 * * *" --timezone America/New_York --from 2026-03-07T00:00:00Z --count 5
        """;

    internal static int Run(
        string[] args, TextWriter output, TextWriter diagnostics, TimeProvider? timeProvider = null)
    {
        if (args.Length == 0 || (args.Length == 1 && IsHelp(args[0]))
            || (args.Length == 2 && (args[0] is "explain" or "validate" or "next") && IsHelp(args[1])))
        {
            output.WriteLine(Help);
            return 0;
        }

        bool json = args.Skip(1).Contains("--json", StringComparer.Ordinal);
        string command = args[0];
        if (command is not ("explain" or "validate" or "next"))
            return UsageError($"Unknown command '{command}'.", diagnostics, json);

        if (args.Length < 2 || args[1].StartsWith("--", StringComparison.Ordinal))
            return UsageError("Provide a quoted cron expression after the command.", diagnostics, json);

        string expression = args[1];
        var settings = new CronSettings();
        DateTimeOffset? from = null;
        int count = DefaultOccurrenceCount;
        var options = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 2; i < args.Length; i++)
        {
            string option = args[i];
            if (!options.Add(option))
                return UsageError($"Option '{option}' was supplied more than once.", diagnostics, json);

            if (option == "--json")
                continue;

            bool supported = command switch
            {
                "explain" => option is "--language" or "--day-format" or "--timezone" or "--time-format",
                "next" => option is "--timezone" or "--from" or "--count",
                _ => false
            };

            if (!supported)
                return UsageError($"Unknown option '{option}' for {command}.", diagnostics, json);

            if (++i >= args.Length || string.IsNullOrWhiteSpace(args[i])
                || args[i].StartsWith("--", StringComparison.Ordinal))
                return UsageError($"Option '{option}' requires a value.", diagnostics, json);

            string value = args[i];
            switch (option)
            {
                case "--from":
                    if (!TryParseReferenceTime(value, out var timestamp))
                        return UsageError("Use an ISO 8601 timestamp with Z or an explicit offset for '--from'.", diagnostics, json);
                    from = timestamp;
                    break;
                case "--count":
                    if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out count)
                        || count is < 1 or > MaxOccurrenceCount)
                    {
                        return UsageError($"Count must be an integer from 1 to {MaxOccurrenceCount}.", diagnostics, json);
                    }
                    break;
                default:
                    string? optionError = ApplyOption(settings, option, value);
                    if (optionError is not null)
                        return UsageError(optionError, diagnostics, json);
                    break;
            }
        }

        if (command == "next")
        {
            return Preview(expression, from ?? (timeProvider ?? TimeProvider.System).GetUtcNow(),
                count, settings.TimeZone, output, diagnostics, json);
        }

        if (!expression.TryToHumanReadable(settings, out var description, out var error))
        {
            WriteError(diagnostics, json, error!.Code, error.Message, error.Field, error.Value);
            return 1;
        }

        if (command == "explain")
            output.WriteLine(json ? JsonSerializer.Serialize(new { schemaVersion = 1, description }) : description);
        else
            output.WriteLine(json ? JsonSerializer.Serialize(new { schemaVersion = 1, valid = true }) : "Valid cron expression.");

        return 0;
    }

    private static bool TryParseReferenceTime(string value, out DateTimeOffset timestamp)
    {
        if (value.EndsWith('Z'))
            value = value[..^1] + "+00:00";

        return DateTimeOffset.TryParseExact(
            value, ReferenceTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out timestamp);
    }

    private static int Preview(
        string expression,
        DateTimeOffset from,
        int count,
        string? timeZoneId,
        TextWriter output,
        TextWriter diagnostics,
        bool json)
    {
        if (string.IsNullOrWhiteSpace(expression))
        {
            WriteError(diagnostics, json, CronValidationErrorCodes.EmptyExpression,
                "Cron expression must not be empty or whitespace.", "expression", expression);
            return 1;
        }

        TimeZoneInfo timeZone;
        try
        {
            timeZone = timeZoneId is null ? TimeZoneInfo.Utc : TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException)
        {
            WriteError(diagnostics, json, CronValidationErrorCodes.InvalidTimeZone, ex.Message,
                nameof(CronSettings.TimeZone), timeZoneId);
            return 1;
        }

        IReadOnlyList<DateTimeOffset> occurrences;
        try
        {
            occurrences = CronSchedule.GetNextOccurrences(expression, from, count, timeZone);
        }
        catch (InvalidCronExpressionException ex)
        {
            var error = ex.ValidationError;
            WriteError(diagnostics, json, error.Code, error.Message, error.Field, error.Value);
            return 1;
        }

        if (json)
            output.WriteLine(JsonSerializer.Serialize(new { schemaVersion = 1, occurrences }));
        else
        {
            foreach (var occurrence in occurrences)
                output.WriteLine(occurrence.ToString(OccurrenceFormat, CultureInfo.InvariantCulture));
        }

        return 0;
    }

    private static string? ApplyOption(CronSettings settings, string option, string value)
    {
        switch (option)
        {
            case "--language":
                settings.Language = value;
                break;
            case "--day-format":
                string format = value.ToLowerInvariant();
                if (format is not ("full" or "short" or "single"))
                    return "Day format must be full, short, or single.";
                settings.DayNameFormat = format;
                break;
            case "--timezone":
                settings.TimeZone = value;
                break;
            case "--time-format":
                try
                {
                    _ = DateTime.UnixEpoch.ToString(value, CultureInfo.InvariantCulture);
                    settings.TimeFormat = value;
                }
                catch (FormatException)
                {
                    return "Provide a valid .NET time format, such as HH:mm.";
                }
                break;
        }

        return null;
    }

    private static bool IsHelp(string arg) => arg is "--help" or "-h";

    private static int UsageError(string message, TextWriter diagnostics, bool json)
    {
        WriteError(diagnostics, json, "invalid_usage", message);
        if (!json)
            diagnostics.WriteLine("Run croncraft --help for examples.");
        return 2;
    }

    private static void WriteError(
        TextWriter diagnostics, bool json, string code, string message, string? field = null, string? value = null)
    {
        diagnostics.WriteLine(json
            ? JsonSerializer.Serialize(new { schemaVersion = 1, error = new { code, message, field, value } })
            : message);
    }
}
